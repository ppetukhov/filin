using System.Collections.Immutable;
using System.Globalization;

using Filin.CodeFixes;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace Filin.Generators.Tests;

public sealed class DeciderAttributeCodeFixTests
{
    const string DomainTypes = """
        public sealed class CreateCourse : ICommand<ActiveCourses>
        {
            public Tags GetTags() => [];
        }

        public sealed class ActiveCourses;
        """;

    [Fact]
    public async Task Fix_AddsShortAttribute_WhenFilinNamespaceIsImported()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            public sealed class CreateCourseDecider : IDecider<CreateCourse, ActiveCourses>
            {
                public static DecideResult Decide(CreateCourse command) => throw new NotImplementedException();
                public static DecideResult Decide(CreateCourse command, ActiveCourses state) => throw new NotImplementedException();
            }

            """ + DomainTypes;

        var result = await ApplyFixAsync(source);

        Assert.Contains("[Decider]\npublic sealed class CreateCourseDecider", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.DoesNotContain("[Filin.Decider]", result.Text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task Fix_AddsQualifiedAttribute_WhenFilinNamespaceIsNotImported()
    {
        const string source = """
            using System;

            namespace Sample;

            public sealed class CreateCourseDecider : Filin.IDecider<CreateCourse, ActiveCourses>
            {
                public static Filin.DecideResult Decide(CreateCourse command) => throw new NotImplementedException();
                public static Filin.DecideResult Decide(CreateCourse command, ActiveCourses state) => throw new NotImplementedException();
            }

            public sealed class CreateCourse : Filin.ICommand<ActiveCourses>
            {
                public Filin.Tags GetTags() => [];
            }

            public sealed class ActiveCourses;
            """;

        var result = await ApplyFixAsync(source);

        Assert.Contains("[Filin.Decider]\npublic sealed class CreateCourseDecider", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task Fix_PreservesExistingAttributesAndDocumentation()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            /// <summary>
            /// Handles course creation.
            /// </summary>
            [Obsolete]
            public sealed class CreateCourseDecider : IDecider<CreateCourse, ActiveCourses>
            {
                public static DecideResult Decide(CreateCourse command) => throw new NotImplementedException();
                public static DecideResult Decide(CreateCourse command, ActiveCourses state) => throw new NotImplementedException();
            }

            """ + DomainTypes;

        var result = await ApplyFixAsync(source);

        var normalized = NormalizeNewLines(result.Text);
        Assert.Contains("/// Handles course creation.\n/// </summary>\n[Obsolete]\n[Decider]\npublic sealed class CreateCourseDecider", normalized, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task Fix_HandlesRecordInNestedType()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            public static class Container
            {
                public sealed record CreateCourseDecider : IDecider<CreateCourse, ActiveCourses>
                {
                    public static DecideResult Decide(CreateCourse command) => throw new NotImplementedException();
                    public static DecideResult Decide(CreateCourse command, ActiveCourses state) => throw new NotImplementedException();
                }
            }

            """ + DomainTypes;

        var result = await ApplyFixAsync(source);

        var normalized = NormalizeNewLines(result.Text);
        Assert.Contains("    [Decider]\n    public sealed record CreateCourseDecider", normalized, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task FixAll_AddsAttributeToAllDecidersInDocument()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            public sealed class CreateCourseDecider : IDecider<CreateCourse, ActiveCourses>
            {
                public static DecideResult Decide(CreateCourse command) => throw new NotImplementedException();
                public static DecideResult Decide(CreateCourse command, ActiveCourses state) => throw new NotImplementedException();
            }

            public sealed class RenameCourseDecider : IDecider<RenameCourse, ActiveCourses>
            {
                public static DecideResult Decide(RenameCourse command) => throw new NotImplementedException();
                public static DecideResult Decide(RenameCourse command, ActiveCourses state) => throw new NotImplementedException();
            }

            public sealed class CreateCourse : ICommand<ActiveCourses>
            {
                public Tags GetTags() => [];
            }

            public sealed class RenameCourse : ICommand<ActiveCourses>
            {
                public Tags GetTags() => [];
            }

            public sealed class ActiveCourses;
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnostics = await GetDiagnosticsAsync(document);

        Assert.Equal(2, diagnostics.Length);

        var provider = new DeciderAttributeCodeFixProvider();
        var fixAllProvider = provider.GetFixAllProvider();
        var fixAllContext = new FixAllContext(
            document,
            provider,
            FixAllScope.Document,
            DeciderAttributeCodeFixProvider.AddDeciderAttributeEquivalenceKey,
            [DiagnosticDescriptors.MissingDeciderAttributeId],
            new DocumentDiagnosticProvider(diagnostics),
            TestContext.Current.CancellationToken);
        var codeAction = await fixAllProvider.GetFixAsync(fixAllContext);

        Assert.NotNull(codeAction);

        var operations = await codeAction.GetOperationsAsync(TestContext.Current.CancellationToken);
        var changedSolution = operations.OfType<ApplyChangesOperation>().Single().ChangedSolution;
        var changedDocument = changedSolution.GetDocument(document.Id)
            ?? throw new InvalidOperationException("Fixed document was not found.");
        var text = NormalizeNewLines((await changedDocument.GetTextAsync(TestContext.Current.CancellationToken)).ToString());

        Assert.Contains("[Decider]\npublic sealed class CreateCourseDecider", text, StringComparison.Ordinal);
        Assert.Contains("[Decider]\npublic sealed class RenameCourseDecider", text, StringComparison.Ordinal);
        Assert.Empty(await GetDiagnosticsAsync(changedDocument));
    }

    [Fact]
    public async Task RemoveAttribute_RemovesOnlyAttributeAndPreservesDocumentation()
    {
        const string source = """
            using Filin;

            namespace Sample;

            /// <summary>
            /// Not a decider.
            /// </summary>
            [Decider]
            public sealed class NotADecider;
            """;

        var result = await ApplyFixAsync(source, DeciderAttributeCodeFixProvider.RemoveDeciderAttributeEquivalenceKey);

        var text = NormalizeNewLines(result.Text);
        Assert.DoesNotContain("[Decider]", text, StringComparison.Ordinal);
        Assert.Contains("/// Not a decider.\n/// </summary>\npublic sealed class NotADecider", text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task RemoveAttribute_KeepsOtherAttributes()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [Obsolete, Decider]
            public sealed class NotADecider;
            """;

        var result = await ApplyFixAsync(source, DeciderAttributeCodeFixProvider.RemoveDeciderAttributeEquivalenceKey);

        var text = NormalizeNewLines(result.Text);
        Assert.DoesNotContain("[Decider]", text, StringComparison.Ordinal);
        Assert.Contains("[Obsolete]\npublic sealed class NotADecider", text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task ImplementInterface_AddsInterfaceInferredFromDecideMethods()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [Decider]
            public sealed class CreateCourseDecider
            {
                public static DecideResult Decide(CreateCourse command) => throw new NotImplementedException();
                public static DecideResult Decide(CreateCourse command, ActiveCourses state) => throw new NotImplementedException();
            }

            """ + DomainTypes;

        var result = await ApplyImplementFixAsync(source, "CreateCourse, ActiveCourses");

        var text = NormalizeNewLines(result.Text);
        Assert.Contains("public sealed class CreateCourseDecider : IDecider<CreateCourse, ActiveCourses>", text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task ImplementInterface_UsesQualifiedName_WhenFilinNamespaceIsNotImported()
    {
        const string source = """
            using System;

            namespace Sample;

            [Filin.Decider]
            public sealed class CreateCourseDecider
            {
                public static Filin.DecideResult Decide(CreateCourse command) => throw new NotImplementedException();
                public static Filin.DecideResult Decide(CreateCourse command, ActiveCourses state) => throw new NotImplementedException();
            }

            public sealed class CreateCourse : Filin.ICommand<ActiveCourses>
            {
                public Filin.Tags GetTags() => [];
            }

            public sealed class ActiveCourses;
            """;

        var result = await ApplyImplementFixAsync(source, "CreateCourse, ActiveCourses");

        var text = NormalizeNewLines(result.Text);
        Assert.Contains("public sealed class CreateCourseDecider : Filin.IDecider<CreateCourse, ActiveCourses>", text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task MissingInterface_InfersStateFromCommandType_WhenSecondDecideMethodIsMissing()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [Decider]
            public sealed class CreateCourseDecider
            {
                public static DecideResult Decide(CreateCourse command) => throw new NotImplementedException();
            }

            public sealed class RenameCourse : ICommand<ActiveCourses>
            {
                public Tags GetTags() => [];
            }

            """ + DomainTypes;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnosis = Assert.Single(await GetDiagnosticsAsync(document));
        var actions = await GetActionsAsync(document, diagnosis);

        Assert.Equal(2, actions.Count);
        Assert.Contains(actions, action => action.EquivalenceKey == DeciderAttributeCodeFixProvider.RemoveDeciderAttributeEquivalenceKey);

        var implementAction = Assert.Single(actions, action =>
            action.EquivalenceKey?.StartsWith(DeciderAttributeCodeFixProvider.ImplementDeciderInterfaceEquivalenceKeyPrefix, StringComparison.Ordinal) == true);
        Assert.Contains("CreateCourse, ActiveCourses", implementAction.Title, StringComparison.Ordinal);
        Assert.DoesNotContain("RenameCourse", implementAction.Title, StringComparison.Ordinal);

        var result = await ApplyImplementFixAsync(source, "CreateCourse, ActiveCourses", requireCompilationSuccessAfterFix: false);

        Assert.Contains(": IDecider<CreateCourse, ActiveCourses>", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task MissingInterface_RestrictsSuggestionsToTwoParameterDecidePair()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [Decider]
            public sealed class RentBikeDecider
            {
                public static DecideResult Decide(RentBike command, RentBikeState state) => throw new NotImplementedException();
            }

            public sealed class RentBike : ICommand<RentBikeState>
            {
                public Tags GetTags() => [];
            }

            public sealed class RepairBike : ICommand<RentBikeState>
            {
                public Tags GetTags() => [];
            }

            public sealed class RentBikeState;
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnosis = Assert.Single(await GetDiagnosticsAsync(document));
        var actions = await GetActionsAsync(document, diagnosis);
        var implementAction = Assert.Single(actions, action =>
            action.EquivalenceKey?.StartsWith(DeciderAttributeCodeFixProvider.ImplementDeciderInterfaceEquivalenceKeyPrefix, StringComparison.Ordinal) == true);

        Assert.Contains("RentBike, RentBikeState", implementAction.Title, StringComparison.Ordinal);
        Assert.DoesNotContain("RepairBike", implementAction.Title, StringComparison.Ordinal);
    }

    [Fact]
    public async Task MissingInterface_OffersOnlyRemoveAction_WhenNoDecideMethodsExist()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [Decider]
            public sealed class CreateCourseDecider;

            public sealed class CreateCourse : ICommand<ActiveCourses>
            {
                public Tags GetTags() => [];
            }

            public sealed class RenameCourse : ICommand<ActiveCourses>
            {
                public Tags GetTags() => [];
            }

            public sealed class ActiveCourses;
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnosis = Assert.Single(await GetDiagnosticsAsync(document));
        var actions = await GetActionsAsync(document, diagnosis);

        var action = Assert.Single(actions);
        Assert.Equal(DeciderAttributeCodeFixProvider.RemoveDeciderAttributeEquivalenceKey, action.EquivalenceKey);
    }

    [Fact]
    public async Task MissingInterface_OffersOnlyRemoveAction_WhenSingleParameterCommandIsNotICommand()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [Decider]
            public sealed class CreateCourseDecider
            {
                public static DecideResult Decide(PlainCommand command) => throw new NotImplementedException();
            }

            public sealed class PlainCommand;

            public sealed class ActiveCourses;
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnosis = Assert.Single(await GetDiagnosticsAsync(document));
        var actions = await GetActionsAsync(document, diagnosis);

        var action = Assert.Single(actions);
        Assert.Equal(DeciderAttributeCodeFixProvider.RemoveDeciderAttributeEquivalenceKey, action.EquivalenceKey);
    }

    [Fact]
    public async Task MissingInterface_OffersOnlyRemoveAction_WhenCommandConstraintIsNotSatisfied()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [Decider]
            public sealed class CreateCourseDecider
            {
                public static DecideResult Decide(string command) => throw new NotImplementedException();
                public static DecideResult Decide(string command, ActiveCourses state) => throw new NotImplementedException();
            }

            public sealed class ActiveCourses;
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnosis = Assert.Single(await GetDiagnosticsAsync(document));
        var actions = await GetActionsAsync(document, diagnosis);

        var action = Assert.Single(actions);
        Assert.Equal(DeciderAttributeCodeFixProvider.RemoveDeciderAttributeEquivalenceKey, action.EquivalenceKey);
    }

    [Fact]
    public async Task FixAll_RemovesAttributeFromAllTypesInDocument()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [Decider]
            public sealed class FirstNotADecider;

            [Decider]
            public sealed class SecondNotADecider;
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnostics = await GetDiagnosticsAsync(document);

        Assert.Equal(2, diagnostics.Length);

        var provider = new DeciderAttributeCodeFixProvider();
        var fixAllProvider = provider.GetFixAllProvider();
        var fixAllContext = new FixAllContext(
            document,
            provider,
            FixAllScope.Document,
            DeciderAttributeCodeFixProvider.RemoveDeciderAttributeEquivalenceKey,
            [DiagnosticDescriptors.MissingDeciderInterfaceId],
            new DocumentDiagnosticProvider(diagnostics),
            TestContext.Current.CancellationToken);
        var codeAction = await fixAllProvider.GetFixAsync(fixAllContext);

        Assert.NotNull(codeAction);

        var operations = await codeAction.GetOperationsAsync(TestContext.Current.CancellationToken);
        var changedSolution = operations.OfType<ApplyChangesOperation>().Single().ChangedSolution;
        var changedDocument = changedSolution.GetDocument(document.Id)
            ?? throw new InvalidOperationException("Fixed document was not found.");
        var text = NormalizeNewLines((await changedDocument.GetTextAsync(TestContext.Current.CancellationToken)).ToString());

        Assert.DoesNotContain("[Decider]", text, StringComparison.Ordinal);
        Assert.Contains("public sealed class FirstNotADecider", text, StringComparison.Ordinal);
        Assert.Contains("public sealed class SecondNotADecider", text, StringComparison.Ordinal);
        Assert.Empty(await GetDiagnosticsAsync(changedDocument));
    }

    [Fact]
    public void FixAllProvider_UsesBatchFixer()
    {
        var provider = new DeciderAttributeCodeFixProvider();

        Assert.Same(WellKnownFixAllProviders.BatchFixer, provider.GetFixAllProvider());
    }

    [Fact]
    public void FixableDiagnosticIds_MatchesAnalyzerSupportedDiagnostics()
    {
        var provider = new DeciderAttributeCodeFixProvider();
        var analyzer = new DeciderAttributeAnalyzer();
        ImmutableArray<string> analyzerDiagnosticIds = [.. analyzer.SupportedDiagnostics.Select(static diagnostic => diagnostic.Id)];

        Assert.Equal(provider.FixableDiagnosticIds, analyzerDiagnosticIds);
    }

    [Theory]
    [InlineData("ru", "Добавить атрибут [Decider]", "Удалить атрибут [Decider]", "Реализовать IDecider<CreateCourse, ActiveCourses>")]
    [InlineData("en", "Add [Decider] attribute", "Remove [Decider] attribute", "Implement IDecider<CreateCourse, ActiveCourses>")]
    [InlineData("de", "Add [Decider] attribute", "Remove [Decider] attribute", "Implement IDecider<CreateCourse, ActiveCourses>")]
    public void FixTitles_AreLocalizedWithEnglishFallback(
        string cultureName,
        string expectedAddTitle,
        string expectedRemoveTitle,
        string expectedImplementTitle)
    {
        var originalCulture = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);

            Assert.Equal(expectedAddTitle, Localization.AddDeciderAttributeTitle);
            Assert.Equal(expectedRemoveTitle, Localization.RemoveDeciderAttributeTitle);
            Assert.Equal(expectedImplementTitle, Localization.GetImplementDeciderInterfaceTitle("CreateCourse", "ActiveCourses"));
        }
        finally
        {
            CultureInfo.CurrentUICulture = originalCulture;
        }
    }

    [Fact]
    public async Task RegisterCodeFixes_IgnoresMissingAttributeDiagnosticOutsideTypeDeclaration()
    {
        const string source = """
            namespace Sample;

            public sealed class Plain
            {
                public void Method() { }
            }
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var root = await document.GetSyntaxRootAsync(TestContext.Current.CancellationToken)
            ?? throw new InvalidOperationException("Syntax root was not created.");
        var diagnostic = Diagnostic.Create(
            DiagnosticDescriptors.MissingDeciderAttribute,
            root.GetLocation(),
            "Sample.Plain");

        var actions = await GetActionsAsync(document, diagnostic);

        Assert.Empty(actions);
    }

    [Fact]
    public async Task RegisterCodeFixes_IgnoresMissingInterfaceDiagnosticOutsideAttribute()
    {
        const string source = """
            namespace Sample;

            public sealed class Plain;
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var root = await document.GetSyntaxRootAsync(TestContext.Current.CancellationToken)
            ?? throw new InvalidOperationException("Syntax root was not created.");
        var declaration = root.DescendantNodes().OfType<TypeDeclarationSyntax>().Single();
        var diagnostic = Diagnostic.Create(
            DiagnosticDescriptors.MissingDeciderInterface,
            declaration.Identifier.GetLocation(),
            "Sample.Plain");

        var actions = await GetActionsAsync(document, diagnostic);

        Assert.Empty(actions);
    }

    [Fact]
    public async Task ImplementInterface_AddsInterfaceToPartialPositionalRecordWithoutBody()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [Decider]
            public sealed partial record CreateCourseDecider(CreateCourse Command);

            public sealed partial record CreateCourseDecider
            {
                public static DecideResult Decide(CreateCourse command) => throw new NotImplementedException();
                public static DecideResult Decide(CreateCourse command, ActiveCourses state) => throw new NotImplementedException();
            }

            public sealed class CreateCourse : ICommand<ActiveCourses>
            {
                public Tags GetTags() => [];
            }

            public sealed class ActiveCourses;
            """;

        var result = await ApplyImplementFixAsync(source, "CreateCourse, ActiveCourses");

        var text = NormalizeNewLines(result.Text);
        Assert.Contains(": IDecider<CreateCourse, ActiveCourses>;", text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task ImplementInterface_AppendsToExistingBaseList()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [Decider]
            public sealed class CreateCourseDecider : BaseDecider
            {
                public static DecideResult Decide(CreateCourse command) => throw new NotImplementedException();
                public static DecideResult Decide(CreateCourse command, ActiveCourses state) => throw new NotImplementedException();
            }

            public class BaseDecider;

            """ + DomainTypes;

        var result = await ApplyImplementFixAsync(source, "CreateCourse, ActiveCourses");

        var text = NormalizeNewLines(result.Text);
        Assert.Contains(": BaseDecider, IDecider<CreateCourse, ActiveCourses>", text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task MissingInterface_OffersOnlyRemoveAction_WhenICommandAndDecideResultAreMissing()
    {
        const string source = """
            namespace Sample;

            [System.Obsolete]
            public sealed class NotADecider;
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source, includeFilinAbstractions: false);
        var root = await document.GetSyntaxRootAsync(TestContext.Current.CancellationToken)
            ?? throw new InvalidOperationException("Syntax root was not created.");
        var attribute = root.DescendantNodes().OfType<AttributeSyntax>().Single();
        var diagnostic = Diagnostic.Create(
            DiagnosticDescriptors.MissingDeciderInterface,
            attribute.GetLocation(),
            "Sample.NotADecider");

        var actions = await GetActionsAsync(document, diagnostic);

        var action = Assert.Single(actions);
        Assert.Equal(DeciderAttributeCodeFixProvider.RemoveDeciderAttributeEquivalenceKey, action.EquivalenceKey);
    }

    [Fact]
    public async Task MissingInterface_OffersOnlyRemoveAction_WhenStateTypeIsError()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [Decider]
            public sealed class CreateCourseDecider
            {
                public static DecideResult Decide(CreateCourse command, MissingState state) => throw new NotImplementedException();
            }

            """ + DomainTypes;

        await AssertOnlyRemoveActionAsync(source, requireCompilationSuccess: false);
    }

    [Fact]
    public async Task MissingInterface_OffersOnlyRemoveAction_WhenCommandTypeIsErrorInTwoParameterDecide()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [Decider]
            public sealed class CreateCourseDecider
            {
                public static DecideResult Decide(MissingCommand command, ActiveCourses state) => throw new NotImplementedException();
            }

            """ + DomainTypes;

        await AssertOnlyRemoveActionAsync(source, requireCompilationSuccess: false);
    }

    [Fact]
    public async Task MissingInterface_OffersOnlyRemoveAction_WhenCommandTypeIsErrorInSingleParameterDecide()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [Decider]
            public sealed class CreateCourseDecider
            {
                public static DecideResult Decide(MissingCommand command) => throw new NotImplementedException();
            }

            """ + DomainTypes;

        await AssertOnlyRemoveActionAsync(source, requireCompilationSuccess: false);
    }

    [Fact]
    public async Task ImplementInterface_InfersTypesFromGenericTypeParameterInTwoParameterDecide()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [Decider]
            public sealed class CreateCourseDecider<TCommand>
                where TCommand : ICommand<ActiveCourses>
            {
                public static DecideResult Decide(TCommand command) => throw new NotImplementedException();
                public static DecideResult Decide(TCommand command, ActiveCourses state) => throw new NotImplementedException();
            }

            """ + DomainTypes;

        var result = await ApplyImplementFixAsync(source, "TCommand, ActiveCourses");

        var text = NormalizeNewLines(result.Text);
        Assert.Contains(": IDecider<TCommand, ActiveCourses>", text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task ImplementInterface_InfersTypesFromGenericTypeParameterInSingleParameterDecide()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [Decider]
            public sealed class CreateCourseDecider<TCommand>
                where TCommand : ICommand<ActiveCourses>
            {
                public static DecideResult Decide(TCommand command) => throw new NotImplementedException();
            }

            """ + DomainTypes;

        var result = await ApplyImplementFixAsync(source, "TCommand, ActiveCourses", requireCompilationSuccessAfterFix: false);

        var text = NormalizeNewLines(result.Text);
        Assert.Contains(": IDecider<TCommand, ActiveCourses>", text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task MissingInterface_OffersOnlyRemoveAction_WhenGenericTypeParameterHasNoICommandConstraint()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [Decider]
            public sealed class CreateCourseDecider<TCommand>
                where TCommand : class
            {
                public static DecideResult Decide(TCommand command) => throw new NotImplementedException();
            }

            public sealed class ActiveCourses;
            """;

        await AssertOnlyRemoveActionAsync(source);
    }

    [Fact]
    public async Task MissingInterface_OffersOnlyRemoveAction_WhenTwoParameterCommandIsArray()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [Decider]
            public sealed class CreateCourseDecider
            {
                public static DecideResult Decide(CreateCourse[] command, ActiveCourses state) => throw new NotImplementedException();
            }

            """ + DomainTypes;

        await AssertOnlyRemoveActionAsync(source);
    }

    [Fact]
    public async Task MissingInterface_OffersOnlyRemoveAction_WhenSingleParameterCommandIsArray()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [Decider]
            public sealed class CreateCourseDecider
            {
                public static DecideResult Decide(CreateCourse[] command) => throw new NotImplementedException();
            }

            """ + DomainTypes;

        await AssertOnlyRemoveActionAsync(source);
    }

    [Fact]
    public async Task ImplementInterface_InfersTypes_WhenCommandImplementsICommandThroughInterfaceInTwoParameterDecide()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [Decider]
            public sealed class CreateCourseDecider
            {
                public static DecideResult Decide(CreateCourse command) => throw new NotImplementedException();
                public static DecideResult Decide(CreateCourse command, ActiveCourses state) => throw new NotImplementedException();
            }

            public interface ICourseCommand : ICommand<ActiveCourses>;

            public sealed class CreateCourse : ICourseCommand
            {
                public Tags GetTags() => [];
            }

            public sealed class ActiveCourses;
            """;

        var result = await ApplyImplementFixAsync(source, "CreateCourse, ActiveCourses");

        var text = NormalizeNewLines(result.Text);
        Assert.Contains(": IDecider<CreateCourse, ActiveCourses>", text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task ImplementInterface_InfersTypes_WhenCommandImplementsICommandThroughInterfaceInSingleParameterDecide()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [Decider]
            public sealed class CreateCourseDecider
            {
                public static DecideResult Decide(CreateCourse command) => throw new NotImplementedException();
            }

            public interface ICourseCommand : ICommand<ActiveCourses>;

            public sealed class CreateCourse : ICourseCommand
            {
                public Tags GetTags() => [];
            }

            public sealed class ActiveCourses;
            """;

        var result = await ApplyImplementFixAsync(source, "CreateCourse, ActiveCourses", requireCompilationSuccessAfterFix: false);

        var text = NormalizeNewLines(result.Text);
        Assert.Contains(": IDecider<CreateCourse, ActiveCourses>", text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task MissingInterface_OffersImplementActionsForMultipleDecidePairs()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [Decider]
            public sealed class CourseDecider
            {
                public static DecideResult Decide(CreateCourse command, ActiveCourses state) => throw new NotImplementedException();
                public static DecideResult Decide(RenameCourse command, ActiveCourses state) => throw new NotImplementedException();
            }

            public sealed class RenameCourse : ICommand<ActiveCourses>
            {
                public Tags GetTags() => [];
            }

            """ + DomainTypes;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnostic = Assert.Single(await GetDiagnosticsAsync(document));
        var actions = await GetActionsAsync(document, diagnostic);
        var implementActions = actions
            .Where(action => action.EquivalenceKey?.StartsWith(DeciderAttributeCodeFixProvider.ImplementDeciderInterfaceEquivalenceKeyPrefix, StringComparison.Ordinal) == true)
            .ToList();

        Assert.Equal(2, implementActions.Count);
        Assert.Contains(implementActions, action => action.Title.Contains("CreateCourse, ActiveCourses", StringComparison.Ordinal));
        Assert.Contains(implementActions, action => action.Title.Contains("RenameCourse, ActiveCourses", StringComparison.Ordinal));
    }

    [Fact]
    public async Task MissingInterface_DeduplicatesCandidatesFromDuplicateDecideDeclarations()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [Decider]
            public sealed class CreateCourseDecider
            {
                public static DecideResult Decide(CreateCourse command, ActiveCourses state) => throw new NotImplementedException();
                public static DecideResult Decide(CreateCourse command, ActiveCourses state) => throw new NotImplementedException();
            }

            """ + DomainTypes;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnostic = Assert.Single(await GetDiagnosticsAsync(document, requireCompilationSuccess: false));
        var actions = await GetActionsAsync(document, diagnostic);

        Assert.Equal(2, actions.Count);
        Assert.Contains(actions, action => action.EquivalenceKey == DeciderAttributeCodeFixProvider.RemoveDeciderAttributeEquivalenceKey);

        var implementAction = Assert.Single(actions, action =>
            action.EquivalenceKey?.StartsWith(DeciderAttributeCodeFixProvider.ImplementDeciderInterfaceEquivalenceKeyPrefix, StringComparison.Ordinal) == true);
        Assert.Contains("CreateCourse, ActiveCourses", implementAction.Title, StringComparison.Ordinal);

        var text = NormalizeNewLines(await ApplyCodeActionAsync(document, implementAction));
        Assert.Contains(": IDecider<CreateCourse, ActiveCourses>", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Fix_AddsGlobalAttribute_WhenFilinNameIsShadowed()
    {
        const string source = """
            using System;

            namespace Sample
            {
                public static class Filin;

                public sealed class CreateCourseDecider : global::Filin.IDecider<CreateCourse, ActiveCourses>
                {
                    public static global::Filin.DecideResult Decide(CreateCourse command) => throw new NotImplementedException();
                    public static global::Filin.DecideResult Decide(CreateCourse command, ActiveCourses state) => throw new NotImplementedException();
                }

                public sealed class CreateCourse : global::Filin.ICommand<ActiveCourses>
                {
                    public global::Filin.Tags GetTags() => [];
                }

                public sealed class ActiveCourses;
            }
            """;

        var result = await ApplyFixAsync(source);

        var text = NormalizeNewLines(result.Text);
        Assert.Contains("    [global::Filin.Decider]\n    public sealed class CreateCourseDecider", text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task ImplementInterface_UsesGlobalName_WhenFilinNameIsShadowed()
    {
        const string source = """
            using System;

            namespace Sample
            {
                public static class Filin;

                [global::Filin.Decider]
                public sealed class CreateCourseDecider
                {
                    public static global::Filin.DecideResult Decide(CreateCourse command) => throw new NotImplementedException();
                    public static global::Filin.DecideResult Decide(CreateCourse command, ActiveCourses state) => throw new NotImplementedException();
                }

                public sealed class CreateCourse : global::Filin.ICommand<ActiveCourses>
                {
                    public global::Filin.Tags GetTags() => [];
                }

                public sealed class ActiveCourses;
            }
            """;

        var result = await ApplyImplementFixAsync(source, "CreateCourse, ActiveCourses");

        var text = NormalizeNewLines(result.Text);
        Assert.Contains(": global::Filin.IDecider<CreateCourse, ActiveCourses>", text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task Fix_AddsGlobalAttribute_WhenFilinMetadataIsMissing()
    {
        const string source = """
            namespace Sample;

            public sealed class CourseDecider;
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source, includeFilinAbstractions: false);
        var root = await document.GetSyntaxRootAsync(TestContext.Current.CancellationToken)
            ?? throw new InvalidOperationException("Syntax root was not created.");
        var declaration = root.DescendantNodes().OfType<TypeDeclarationSyntax>().Single();
        var diagnostic = Diagnostic.Create(
            DiagnosticDescriptors.MissingDeciderAttribute,
            declaration.Identifier.GetLocation(),
            "Sample.CourseDecider");
        var actions = await GetActionsAsync(document, diagnostic);
        var action = Assert.Single(actions);

        Assert.Equal(DeciderAttributeCodeFixProvider.AddDeciderAttributeEquivalenceKey, action.EquivalenceKey);

        var text = NormalizeNewLines(await ApplyCodeActionAsync(document, action));
        Assert.Contains("[global::Filin.Decider]\npublic sealed class CourseDecider", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ImplementInterface_UsesGlobalName_WhenDeciderMetadataIsMissing()
    {
        const string source = """
            using System;

            namespace Filin
            {
                public sealed class DecideResult;

                public interface ICommand<TState>
                {
                }
            }

            namespace Sample
            {
                [Obsolete]
                public sealed class CourseDecider
                {
                    public static Filin.DecideResult Decide(CreateCourse command, ActiveCourses state) => throw new NotImplementedException();
                }

                public sealed class CreateCourse : Filin.ICommand<ActiveCourses>;

                public sealed class ActiveCourses;
            }
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source, includeFilinAbstractions: false);
        var root = await document.GetSyntaxRootAsync(TestContext.Current.CancellationToken)
            ?? throw new InvalidOperationException("Syntax root was not created.");
        var attribute = root.DescendantNodes().OfType<AttributeSyntax>().Single();
        var diagnostic = Diagnostic.Create(
            DiagnosticDescriptors.MissingDeciderInterface,
            attribute.GetLocation(),
            "Sample.CourseDecider");
        var actions = await GetActionsAsync(document, diagnostic);
        var implementAction = Assert.Single(actions, action =>
            action.EquivalenceKey?.StartsWith(DeciderAttributeCodeFixProvider.ImplementDeciderInterfaceEquivalenceKeyPrefix, StringComparison.Ordinal) == true);

        Assert.Contains("CreateCourse, ActiveCourses", implementAction.Title, StringComparison.Ordinal);

        var text = NormalizeNewLines(await ApplyCodeActionAsync(document, implementAction));
        Assert.Contains(": global::Filin.IDecider<CreateCourse, ActiveCourses>", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ImplementInterface_UsesFullyQualifiedCommandName_WhenShortNameIsShadowed()
    {
        const string source = """
            using System;
            using Domain;
            using Filin;

            namespace Domain
            {
                public sealed class CreateCourse : ICommand<ActiveCourses>
                {
                    public Tags GetTags() => [];
                }

                public sealed class ActiveCourses;
            }

            namespace Sample
            {
                public sealed class CreateCourse;

                [Decider]
                public sealed class CourseDecider
                {
                    public static DecideResult Decide(Domain.CreateCourse command) => throw new NotImplementedException();
                    public static DecideResult Decide(Domain.CreateCourse command, Domain.ActiveCourses state) => throw new NotImplementedException();
                }
            }
            """;

        var result = await ApplyImplementFixAsync(source, "CreateCourse, ActiveCourses");

        var text = NormalizeNewLines(result.Text);
        Assert.Contains(": IDecider<global::Domain.CreateCourse, ActiveCourses>", text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    static async Task AssertOnlyRemoveActionAsync(string source, bool requireCompilationSuccess = true)
    {
        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnosis = Assert.Single(await GetDiagnosticsAsync(document, requireCompilationSuccess));
        var actions = await GetActionsAsync(document, diagnosis);

        var action = Assert.Single(actions);
        Assert.Equal(DeciderAttributeCodeFixProvider.RemoveDeciderAttributeEquivalenceKey, action.EquivalenceKey);
    }

    static async Task<string> ApplyCodeActionAsync(Document document, CodeAction codeAction)
    {
        var operations = await codeAction.GetOperationsAsync(TestContext.Current.CancellationToken);
        var changedSolution = operations.OfType<ApplyChangesOperation>().Single().ChangedSolution;
        var changedDocument = changedSolution.GetDocument(document.Id)
            ?? throw new InvalidOperationException("Fixed document was not found.");

        return (await changedDocument.GetTextAsync(TestContext.Current.CancellationToken)).ToString();
    }

    static Task<FixResult> ApplyFixAsync(string source) =>
        ApplyFixAsync(source, DeciderAttributeCodeFixProvider.AddDeciderAttributeEquivalenceKey);

    static async Task<FixResult> ApplyFixAsync(string source, string equivalenceKey, bool requireCompilationSuccessAfterFix = true)
    {
        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);

        return await ApplyFixAsync(document, action => action.EquivalenceKey == equivalenceKey, requireCompilationSuccessAfterFix);
    }

    static async Task<FixResult> ApplyImplementFixAsync(
        string source,
        string expectedTypesInTitle,
        bool requireCompilationSuccessAfterFix = true)
    {
        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);

        return await ApplyFixAsync(
            document,
            action =>
                action.EquivalenceKey?.StartsWith(DeciderAttributeCodeFixProvider.ImplementDeciderInterfaceEquivalenceKeyPrefix, StringComparison.Ordinal) == true &&
                action.Title.Contains(expectedTypesInTitle, StringComparison.Ordinal),
            requireCompilationSuccessAfterFix);
    }

    static async Task<FixResult> ApplyFixAsync(
        Document document,
        Func<CodeAction, bool> actionSelector,
        bool requireCompilationSuccessAfterFix)
    {
        var diagnostics = await GetDiagnosticsAsync(document);
        var diagnostic = Assert.Single(diagnostics);
        var actions = await GetActionsAsync(document, diagnostic);
        var codeAction = actions.Single(actionSelector);
        var operations = await codeAction.GetOperationsAsync(TestContext.Current.CancellationToken);
        var changedSolution = operations.OfType<ApplyChangesOperation>().Single().ChangedSolution;
        var changedDocument = changedSolution.GetDocument(document.Id)
            ?? throw new InvalidOperationException("Fixed document was not found.");
        var text = (await changedDocument.GetTextAsync(TestContext.Current.CancellationToken)).ToString();
        var remainingDiagnostics = await GetDiagnosticsAsync(changedDocument, requireCompilationSuccessAfterFix);

        return new FixResult(text, remainingDiagnostics);
    }

    static async Task<List<CodeAction>> GetActionsAsync(Document document, Diagnostic diagnostic)
    {
        var actions = new List<CodeAction>();
        var codeFixContext = new CodeFixContext(
            document,
            diagnostic,
            (action, _) => actions.Add(action),
            TestContext.Current.CancellationToken);

        await new DeciderAttributeCodeFixProvider().RegisterCodeFixesAsync(codeFixContext);

        return actions;
    }

    static Document CreateDocument(AdhocWorkspace workspace, string source, bool includeFilinAbstractions = true)
    {
        ImmutableArray<MetadataReference> metadataReferences = includeFilinAbstractions
            ? GeneratorHarness.MetadataReferences
            :
            [
                .. GeneratorHarness.MetadataReferences.Where(static reference =>
                    reference is not PortableExecutableReference { FilePath: string path } ||
                    !string.Equals(Path.GetFileName(path), "Filin.Abstractions.dll", StringComparison.OrdinalIgnoreCase))
            ];
        var projectInfo = ProjectInfo.Create(
            ProjectId.CreateNewId(),
            VersionStamp.Create(),
            "TestProject",
            "TestProject",
            LanguageNames.CSharp,
            compilationOptions: new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable),
            parseOptions: new CSharpParseOptions(LanguageVersion.Preview),
            metadataReferences: metadataReferences);
        var project = workspace.AddProject(projectInfo);

        return workspace.AddDocument(project.Id, "TestSource.cs", SourceText.From(source));
    }

    static async Task<ImmutableArray<Diagnostic>> GetDiagnosticsAsync(Document document, bool requireCompilationSuccess = true)
    {
        var compilation = await document.Project.GetCompilationAsync()
            ?? throw new InvalidOperationException("Compilation was not created.");

        if (requireCompilationSuccess)
        {
            Assert.Empty(compilation.GetDiagnostics().Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));
        }

        var diagnostics = await compilation
            .WithAnalyzers([new DeciderAttributeAnalyzer()])
            .GetAnalyzerDiagnosticsAsync();

        return
        [
            .. diagnostics.Where(static diagnostic =>
                diagnostic.Id is DiagnosticDescriptors.MissingDeciderAttributeId or DiagnosticDescriptors.MissingDeciderInterfaceId)
        ];
    }

    static string NormalizeNewLines(string value) => value.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');

    sealed record FixResult(string Text, ImmutableArray<Diagnostic> RemainingDiagnostics);

    sealed class DocumentDiagnosticProvider(ImmutableArray<Diagnostic> diagnostics) : FixAllContext.DiagnosticProvider
    {
        public override Task<IEnumerable<Diagnostic>> GetAllDiagnosticsAsync(Project project, CancellationToken cancellationToken) =>
            Task.FromResult<IEnumerable<Diagnostic>>(diagnostics);

        public override Task<IEnumerable<Diagnostic>> GetDocumentDiagnosticsAsync(Document document, CancellationToken cancellationToken) =>
            Task.FromResult<IEnumerable<Diagnostic>>(diagnostics);

        public override Task<IEnumerable<Diagnostic>> GetProjectDiagnosticsAsync(Project project, CancellationToken cancellationToken) =>
            Task.FromResult<IEnumerable<Diagnostic>>([]);
    }
}
