using System.Collections.Immutable;
using System.Globalization;

using Filin.CodeFixes;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace Filin.Generators.Tests;

public sealed class ProjectorIdCodeFixTests
{
    const string ProjectorMembers = """
        public static ProjectorId ProjectorId => new("CreateCourse");

        public static ProjectionId GetProjectionId(Tags tags) => throw new NotImplementedException();

        public static DcbQuery GetQuery(Tags tags) => throw new NotImplementedException();

        public static CourseState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();

        public static CourseState Project(DcbEventSequenced domainEvent, CourseState state) => throw new NotImplementedException();
        """;

    [Fact]
    public async Task Fix_AddsShortAttributeWithTrimmedTypeName()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            public sealed partial class CreateCourseStateProjector : IProjector<CourseState>
            {
            //__PROJECTOR_MEMBERS__
            }

            public sealed record CourseState;
            """;

        var result = await ApplyFixAsync(source);

        Assert.Contains("[ProjectorId(\"CreateCourse\")]\npublic sealed partial class CreateCourseStateProjector", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.DoesNotContain("[Filin.ProjectorId", result.Text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task Fix_AddsQualifiedAttribute_WhenFilinNamespaceIsNotImported()
    {
        const string source = """
            using System;

            namespace Sample;

            public sealed partial class CreateCourseProjector : Filin.IProjector<CourseState>
            {
                public static Filin.ProjectorId ProjectorId => new("CreateCourse");

                public static Filin.ProjectionId GetProjectionId(Filin.Tags tags) => throw new NotImplementedException();

                public static Filin.DcbQuery GetQuery(Filin.Tags tags) => throw new NotImplementedException();

                public static CourseState Project(Filin.DcbEventSequenced domainEvent) => throw new NotImplementedException();

                public static CourseState Project(Filin.DcbEventSequenced domainEvent, CourseState state) => throw new NotImplementedException();
            }

            public sealed record CourseState;
            """;

        var result = await ApplyFixAsync(source);

        Assert.Contains("[Filin.ProjectorId(\"CreateCourse\")]\npublic sealed partial class CreateCourseProjector", NormalizeNewLines(result.Text), StringComparison.Ordinal);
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
            /// Projects course state.
            /// </summary>
            [Obsolete]
            public sealed partial class CreateCourseProjector : IProjector<CourseState>
            {
            //__PROJECTOR_MEMBERS__
            }

            public sealed record CourseState;
            """;

        var result = await ApplyFixAsync(source);

        var normalized = NormalizeNewLines(result.Text);
        Assert.Contains("/// Projects course state.\n/// </summary>\n[Obsolete]\n[ProjectorId(\"CreateCourse\")]\npublic sealed partial class CreateCourseProjector", normalized, StringComparison.Ordinal);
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
                public sealed record CreateCourseProjector : IProjector<CourseState>
                {
                //__PROJECTOR_MEMBERS__
                }
            }

            public sealed record CourseState;
            """;

        var result = await ApplyFixAsync(source);

        var normalized = NormalizeNewLines(result.Text);
        Assert.Contains("    [ProjectorId(\"CreateCourse\")]\n    public sealed record CreateCourseProjector", normalized, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task FixAll_AddsAttributeToAllProjectorsInDocument()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            public sealed partial class CreateCourseProjector : IProjector<CourseState>
            {
            //__PROJECTOR_MEMBERS__
            }

            public sealed partial class RenameCourseStateProjector : IProjector<CourseState>
            {
            //__PROJECTOR_MEMBERS__
            }

            public sealed record CourseState;
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnostics = await GetDiagnosticsAsync(document);

        Assert.Equal(2, diagnostics.Length);

        var provider = new ProjectorIdCodeFixProvider();
        var fixAllProvider = provider.GetFixAllProvider();
        var fixAllContext = new FixAllContext(
            document,
            provider,
            FixAllScope.Document,
            ProjectorIdCodeFixProvider.AddProjectorIdAttributeEquivalenceKey,
            [DiagnosticDescriptors.MissingProjectorIdAttributeId],
            new DocumentDiagnosticProvider(diagnostics),
            TestContext.Current.CancellationToken);
        var codeAction = await fixAllProvider.GetFixAsync(fixAllContext);

        Assert.NotNull(codeAction);

        var operations = await codeAction.GetOperationsAsync(TestContext.Current.CancellationToken);
        var changedSolution = operations.OfType<ApplyChangesOperation>().Single().ChangedSolution;
        var changedDocument = changedSolution.GetDocument(document.Id)!;
        var text = NormalizeNewLines((await changedDocument.GetTextAsync(TestContext.Current.CancellationToken)).ToString());

        Assert.Contains("[ProjectorId(\"CreateCourse\")]", text, StringComparison.Ordinal);
        Assert.Contains("[ProjectorId(\"RenameCourse\")]", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RemoveFix_RemovesSingleAttributeAndKeepsDocumentation()
    {
        const string source = """
            using Filin;

            namespace Sample;

            /// <summary>
            /// Not a projector.
            /// </summary>
            [ProjectorId("CreateCourse")]
            public sealed class NotAProjector;
            """;

        var result = await ApplyFixAsync(source, ProjectorIdCodeFixProvider.RemoveProjectorIdAttributeEquivalenceKey);

        var normalized = NormalizeNewLines(result.Text);
        Assert.DoesNotContain("[ProjectorId", normalized, StringComparison.Ordinal);
        Assert.Contains("/// Not a projector.\n/// </summary>\npublic sealed class NotAProjector;", normalized, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task RemoveFix_RemovesOnlyProjectorIdFromAttributeList()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [Obsolete, ProjectorId("CreateCourse")]
            public sealed class NotAProjector;
            """;

        var result = await ApplyFixAsync(source, ProjectorIdCodeFixProvider.RemoveProjectorIdAttributeEquivalenceKey);

        Assert.Contains("[Obsolete]", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.DoesNotContain("ProjectorId", result.Text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task ImplementFix_UsesStateFromProjectMethods()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [ProjectorId("CreateCourse")]
            public sealed class CreateCourseProjector
            {
                public static ProjectorId ProjectorId => new("CreateCourse");

                public static ProjectionId GetProjectionId(Tags tags) => throw new NotImplementedException();

                public static DcbQuery GetQuery(Tags tags) => throw new NotImplementedException();

                public static CourseState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();

                public static CourseState Project(DcbEventSequenced domainEvent, CourseState state) => throw new NotImplementedException();
            }

            public sealed record CourseState;
            """;

        var result = await ApplyImplementFixAsync(source, "IProjector<CourseState>");

        Assert.Contains(": IProjector<CourseState>", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task ImplementFix_InfersStateFromSingleParameterProjectMethod()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [ProjectorId("CreateCourse")]
            public sealed class CreateCourseProjector
            {
                public static CourseState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
            }

            public sealed record CourseState;
            """;

        var result = await ApplyImplementFixAsync(source, "IProjector<CourseState>", requireCompilationSuccessAfterFix: false);

        Assert.Contains(": IProjector<CourseState>", NormalizeNewLines(result.Text), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ImplementFix_InfersStateFromTwoParameterProjectMethod()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [ProjectorId("CreateCourse")]
            public sealed class CreateCourseProjector
            {
                public static CourseState Project(DcbEventSequenced domainEvent, CourseState state) => throw new NotImplementedException();
            }

            public sealed record CourseState;
            """;

        var result = await ApplyImplementFixAsync(source, "IProjector<CourseState>", requireCompilationSuccessAfterFix: false);

        Assert.Contains(": IProjector<CourseState>", NormalizeNewLines(result.Text), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ImplementFix_DoesNotOfferAction_WhenProjectSignatureIsInvalid()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [ProjectorId("CreateCourse")]
            public sealed class CreateCourseProjector
            {
                public static CourseState Project(DcbEventSequenced domainEvent, CourseState state, int extra) => throw new NotImplementedException();
            }

            public sealed record CourseState;
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnostic = Assert.Single(await GetDiagnosticsAsync(document));
        var actions = await GetActionsAsync(document, diagnostic);

        Assert.Single(actions);
        Assert.Equal(ProjectorIdCodeFixProvider.RemoveProjectorIdAttributeEquivalenceKey, actions[0].EquivalenceKey);
    }

    [Fact]
    public async Task ImplementFix_OffersDistinctActionsForDistinctStateTypes()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [ProjectorId("CreateCourse")]
            public sealed class CreateCourseProjector
            {
                public static FirstState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();

                public static SecondState Project(DcbEventSequenced domainEvent, SecondState state) => throw new NotImplementedException();
            }

            public sealed record FirstState;

            public sealed record SecondState;
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnostic = Assert.Single(await GetDiagnosticsAsync(document));
        var actions = await GetActionsAsync(document, diagnostic);

        Assert.Equal(3, actions.Count);
        Assert.Contains(actions, action => action.Title == "Implement IProjector<FirstState>");
        Assert.Contains(actions, action => action.Title == "Implement IProjector<SecondState>");
    }

    [Fact]
    public async Task ImplementFix_UsesGlobalQualifiedInterfaceName_WhenAmbiguous()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            public interface IProjector<T>;

            [ProjectorId("CreateCourse")]
            public sealed class CreateCourseProjector
            {
                public static ProjectorId ProjectorId => new("CreateCourse");

                public static ProjectionId GetProjectionId(Tags tags) => throw new NotImplementedException();

                public static DcbQuery GetQuery(Tags tags) => throw new NotImplementedException();

                public static CourseState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();

                public static CourseState Project(DcbEventSequenced domainEvent, CourseState state) => throw new NotImplementedException();
            }

            public sealed record CourseState;
            """;

        var result = await ApplyImplementFixAsync(source, "IProjector<CourseState>");

        Assert.Contains(": Filin.IProjector<CourseState>", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Theory]
    [InlineData("ru", "Добавить атрибут [ProjectorId]", "Удалить атрибут [ProjectorId]", "Реализовать IProjector<CourseState>")]
    [InlineData("en", "Add [ProjectorId] attribute", "Remove [ProjectorId] attribute", "Implement IProjector<CourseState>")]
    [InlineData("de", "Add [ProjectorId] attribute", "Remove [ProjectorId] attribute", "Implement IProjector<CourseState>")]
    public void CodeFixTitles_AreLocalizedWithEnglishFallback(
        string cultureName,
        string expectedAddTitle,
        string expectedRemoveTitle,
        string expectedImplementTitle)
    {
        var originalCulture = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);

            Assert.Equal(expectedAddTitle, Localization.AddProjectorIdAttributeTitle);
            Assert.Equal(expectedRemoveTitle, Localization.RemoveProjectorIdAttributeTitle);
            Assert.Equal(expectedImplementTitle, Localization.GetImplementProjectorInterfaceTitle("CourseState"));
        }
        finally
        {
            CultureInfo.CurrentUICulture = originalCulture;
        }
    }

    static Task<FixResult> ApplyFixAsync(string source) =>
        ApplyFixAsync(source, ProjectorIdCodeFixProvider.AddProjectorIdAttributeEquivalenceKey);

    static async Task<FixResult> ApplyImplementFixAsync(
        string source,
        string expectedTitle,
        bool requireCompilationSuccessAfterFix = true)
    {
        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);

        return await ApplyFixAsync(
            document,
            action =>
                action.EquivalenceKey?.StartsWith(ProjectorIdCodeFixProvider.ImplementProjectorInterfaceEquivalenceKeyPrefix, StringComparison.Ordinal) == true &&
                action.Title.Contains(expectedTitle, StringComparison.Ordinal),
            requireCompilationSuccessAfterFix);
    }

    static async Task<FixResult> ApplyFixAsync(string source, string equivalenceKey, bool requireCompilationSuccessAfterFix = true)
    {
        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);

        return await ApplyFixAsync(document, action => action.EquivalenceKey == equivalenceKey, requireCompilationSuccessAfterFix);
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

        await new ProjectorIdCodeFixProvider().RegisterCodeFixesAsync(codeFixContext);

        return actions;
    }

    static Document CreateDocument(AdhocWorkspace workspace, string source)
    {
        source = source.Replace("//__PROJECTOR_MEMBERS__", ProjectorMembers, StringComparison.Ordinal);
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
            metadataReferences: GeneratorHarness.MetadataReferences);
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
            .WithAnalyzers([new ProjectorIdAttributeAnalyzer()])
            .GetAnalyzerDiagnosticsAsync();

        return
        [
            .. diagnostics.Where(static diagnostic =>
                diagnostic.Id is DiagnosticDescriptors.MissingProjectorIdAttributeId or DiagnosticDescriptors.MissingProjectorInterfaceId)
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
