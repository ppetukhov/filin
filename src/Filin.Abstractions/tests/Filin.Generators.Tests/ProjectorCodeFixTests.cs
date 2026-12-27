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

public sealed class ProjectorCodeFixTests
{
    const string ProjectorMembers = """
        public static ProjectorId ProjectorId => new("CreateCourse");
        public static bool InMemoryOnly => false;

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

        Assert.Contains("[Projector(\"CreateCourse\")]\npublic sealed partial class CreateCourseStateProjector", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.DoesNotContain("[Filin.Projector", result.Text, StringComparison.Ordinal);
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
                public static bool InMemoryOnly => false;

                public static Filin.ProjectionId GetProjectionId(Filin.Tags tags) => throw new NotImplementedException();

                public static Filin.DcbQuery GetQuery(Filin.Tags tags) => throw new NotImplementedException();

                public static CourseState Project(Filin.DcbEventSequenced domainEvent) => throw new NotImplementedException();

                public static CourseState Project(Filin.DcbEventSequenced domainEvent, CourseState state) => throw new NotImplementedException();
            }

            public sealed record CourseState;
            """;

        var result = await ApplyFixAsync(source);

        Assert.Contains("[Filin.Projector(\"CreateCourse\")]\npublic sealed partial class CreateCourseProjector", NormalizeNewLines(result.Text), StringComparison.Ordinal);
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
        Assert.Contains("/// Projects course state.\n/// </summary>\n[Obsolete]\n[Projector(\"CreateCourse\")]\npublic sealed partial class CreateCourseProjector", normalized, StringComparison.Ordinal);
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
        Assert.Contains("    [Projector(\"CreateCourse\")]\n    public sealed record CreateCourseProjector", normalized, StringComparison.Ordinal);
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

        var provider = new ProjectorCodeFixProvider();
        var fixAllProvider = provider.GetFixAllProvider();
        var fixAllContext = new FixAllContext(
            document,
            provider,
            FixAllScope.Document,
            ProjectorCodeFixProvider.AddProjectorAttributeEquivalenceKey,
            [DiagnosticDescriptors.MissingProjectorAttributeId],
            new DocumentDiagnosticProvider(diagnostics),
            TestContext.Current.CancellationToken);
        var codeAction = await fixAllProvider.GetFixAsync(fixAllContext);

        Assert.NotNull(codeAction);

        var operations = await codeAction.GetOperationsAsync(TestContext.Current.CancellationToken);
        var changedSolution = operations.OfType<ApplyChangesOperation>().Single().ChangedSolution;
        var changedDocument = changedSolution.GetDocument(document.Id)!;
        var text = NormalizeNewLines((await changedDocument.GetTextAsync(TestContext.Current.CancellationToken)).ToString());

        Assert.Contains("[Projector(\"CreateCourse\")]", text, StringComparison.Ordinal);
        Assert.Contains("[Projector(\"RenameCourse\")]", text, StringComparison.Ordinal);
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
            [Projector("CreateCourse")]
            public sealed class NotAProjector;
            """;

        var result = await ApplyFixAsync(source, ProjectorCodeFixProvider.RemoveProjectorAttributeEquivalenceKey);

        var normalized = NormalizeNewLines(result.Text);
        Assert.DoesNotContain("[Projector", normalized, StringComparison.Ordinal);
        Assert.Contains("/// Not a projector.\n/// </summary>\npublic sealed class NotAProjector;", normalized, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task RemoveFix_RemovesOnlyProjectorFromAttributeList()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [Obsolete, Projector("CreateCourse")]
            public sealed class NotAProjector;
            """;

        var result = await ApplyFixAsync(source, ProjectorCodeFixProvider.RemoveProjectorAttributeEquivalenceKey);

        Assert.Contains("[Obsolete]", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.DoesNotContain("[Projector", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task ImplementFix_UsesStateFromProjectMethods()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [Projector("CreateCourse")]
            public sealed class CreateCourseProjector
            {
                public static ProjectorId ProjectorId => new("CreateCourse");
                public static bool InMemoryOnly => false;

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
    public async Task ImplementFix_HandlesSemicolonTypeDeclaration()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [Projector("CreateCourse")]
            public sealed partial class CreateCourseProjector;

            public sealed partial class CreateCourseProjector
            {
                public static CourseState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
            }

            public sealed record CourseState;
            """;

        var result = await ApplyImplementFixAsync(source, "IProjector<CourseState>", requireCompilationSuccessAfterFix: false);

        Assert.Contains(": IProjector<CourseState>;", NormalizeNewLines(result.Text), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ImplementFix_InfersStateFromSingleParameterProjectMethod()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [Projector("CreateCourse")]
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

            [Projector("CreateCourse")]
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

            [Projector("CreateCourse")]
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
        Assert.Equal(ProjectorCodeFixProvider.RemoveProjectorAttributeEquivalenceKey, actions[0].EquivalenceKey);
    }

    [Fact]
    public async Task ImplementFix_OffersDistinctActionsForDistinctStateTypes()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [Projector("CreateCourse")]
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

            [Projector("CreateCourse")]
            public sealed class CreateCourseProjector
            {
                public static ProjectorId ProjectorId => new("CreateCourse");
                public static bool InMemoryOnly => false;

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

    [Fact]
    public async Task ImplementFix_AppendsInterfaceToExistingBaseList()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            public interface IMarker;

            [Projector("CreateCourse")]
            public sealed class CreateCourseProjector : IMarker
            {
                public static ProjectorId ProjectorId => new("CreateCourse");
                public static bool InMemoryOnly => false;

                public static ProjectionId GetProjectionId(Tags tags) => throw new NotImplementedException();

                public static DcbQuery GetQuery(Tags tags) => throw new NotImplementedException();

                public static CourseState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();

                public static CourseState Project(DcbEventSequenced domainEvent, CourseState state) => throw new NotImplementedException();
            }

            public sealed record CourseState;
            """;

        var result = await ApplyImplementFixAsync(source, "IProjector<CourseState>");

        Assert.Contains(": IMarker, IProjector<CourseState>", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task AddFix_UsesGlobalQualifiedAttributeName_WhenAmbiguous()
    {
        const string source = """
            using System;

            namespace Sample;

            public sealed class ProjectorAttribute(string name) : Attribute
            {
                public string Name => name;
            }

            public sealed class Filin;

            public sealed partial class CreateCourseProjector : global::Filin.IProjector<CourseState>
            {
                public static global::Filin.ProjectorId ProjectorId => new("CreateCourse");
                public static bool InMemoryOnly => false;

                public static global::Filin.ProjectionId GetProjectionId(global::Filin.Tags tags) => throw new NotImplementedException();

                public static global::Filin.DcbQuery GetQuery(global::Filin.Tags tags) => throw new NotImplementedException();

                public static CourseState Project(global::Filin.DcbEventSequenced domainEvent) => throw new NotImplementedException();

                public static CourseState Project(global::Filin.DcbEventSequenced domainEvent, CourseState state) => throw new NotImplementedException();
            }

            public sealed record CourseState;
            """;

        var result = await ApplyFixAsync(source);

        Assert.Contains("[global::Filin.Projector(\"CreateCourse\")]\npublic sealed partial class CreateCourseProjector", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task ImplementFix_UsesGlobalQualifiedInterfaceName_WhenNamespaceIsAmbiguous()
    {
        const string source = """
            using System;

            namespace Sample;

            public interface IProjector<T>;

            public sealed class Filin;

            [global::Filin.Projector("CreateCourse")]
            public sealed class CreateCourseProjector
            {
                public static global::Filin.ProjectorId ProjectorId => new("CreateCourse");
                public static bool InMemoryOnly => false;

                public static global::Filin.ProjectionId GetProjectionId(global::Filin.Tags tags) => throw new NotImplementedException();

                public static global::Filin.DcbQuery GetQuery(global::Filin.Tags tags) => throw new NotImplementedException();

                public static CourseState Project(global::Filin.DcbEventSequenced domainEvent) => throw new NotImplementedException();

                public static CourseState Project(global::Filin.DcbEventSequenced domainEvent, CourseState state) => throw new NotImplementedException();
            }

            public sealed record CourseState;
            """;

        var result = await ApplyImplementFixAsync(source, "IProjector<CourseState>");

        Assert.Contains(": global::Filin.IProjector<CourseState>", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task ImplementFix_QualifiesStateType_WhenMinimalNameIsAmbiguous()
    {
        const string source = """
            using System;
            using Filin;
            using Other;

            namespace Other
            {
                public sealed record CourseState;
            }

            namespace Sample
            {
                public sealed record CourseState;

                [Projector("CreateCourse")]
                public sealed class CreateCourseProjector
                {
                    public static ProjectorId ProjectorId => new("CreateCourse");
                    public static bool InMemoryOnly => false;

                    public static ProjectionId GetProjectionId(Tags tags) => throw new NotImplementedException();

                    public static DcbQuery GetQuery(Tags tags) => throw new NotImplementedException();

                    public static Other.CourseState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();

                    public static Other.CourseState Project(DcbEventSequenced domainEvent, Other.CourseState state) => throw new NotImplementedException();
                }
            }
            """;

        var result = await ApplyImplementFixAsync(source, "IProjector<");

        Assert.Contains(": IProjector<global::Other.CourseState>", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Theory]
    [InlineData("public CourseState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();")]
    [InlineData("internal static CourseState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();")]
    [InlineData("public static CourseState Project<TState>(DcbEventSequenced domainEvent) => throw new NotImplementedException();")]
    [InlineData("public static ref CourseState Project(DcbEventSequenced domainEvent) => ref _state;")]
    [InlineData("public static CourseState Project(DcbEventSequenced domainEvent, params object[] rest) => throw new NotImplementedException();")]
    [InlineData("public static CourseState Project(ref DcbEventSequenced domainEvent) => throw new NotImplementedException();")]
    [InlineData("public static CourseState Project(Tags tags) => throw new NotImplementedException();")]
    [InlineData("public static OtherState Project(DcbEventSequenced domainEvent, CourseState state) => throw new NotImplementedException();")]
    public async Task ImplementFix_DoesNotOfferAction_ForInvalidProjectMethod(string projectMethod)
    {
        var source = """
            using System;
            using Filin;

            namespace Sample;

            [Projector("CreateCourse")]
            public sealed class CreateCourseProjector
            {
                private static CourseState _state = null!;

                //__PROJECT_METHOD__
            }

            public sealed record CourseState;

            public sealed record OtherState;
            """.Replace("//__PROJECT_METHOD__", projectMethod, StringComparison.Ordinal);

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnostic = Assert.Single(await GetDiagnosticsAsync(document));
        var actions = await GetActionsAsync(document, diagnostic);

        Assert.Single(actions);
        Assert.Equal(ProjectorCodeFixProvider.RemoveProjectorAttributeEquivalenceKey, actions[0].EquivalenceKey);
    }

    [Fact]
    public async Task ImplementFix_OffersOnlyValidCandidate_WhenSomeProjectMethodsAreInvalid()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [Projector("CreateCourse")]
            public sealed class CreateCourseProjector
            {
                public static CourseState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();

                public static OtherState Project(DcbEventSequenced domainEvent, CourseState state) => throw new NotImplementedException();
            }

            public sealed record CourseState;

            public sealed record OtherState;
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnostic = Assert.Single(await GetDiagnosticsAsync(document));
        var actions = await GetActionsAsync(document, diagnostic);

        Assert.Equal(2, actions.Count);
        Assert.Contains(actions, action => action.Title == "Implement IProjector<CourseState>");
        Assert.DoesNotContain(actions, action => action.Title == "Implement IProjector<OtherState>");
    }

    [Theory]
    [InlineData("ru", "Добавить атрибут [Projector]", "Удалить атрибут [Projector]", "Реализовать IProjector<CourseState>")]
    [InlineData("en", "Add [Projector] attribute", "Remove [Projector] attribute", "Implement IProjector<CourseState>")]
    [InlineData("de", "Add [Projector] attribute", "Remove [Projector] attribute", "Implement IProjector<CourseState>")]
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

            Assert.Equal(expectedAddTitle, Localization.AddProjectorAttributeTitle);
            Assert.Equal(expectedRemoveTitle, Localization.RemoveProjectorAttributeTitle);
            Assert.Equal(expectedImplementTitle, Localization.GetImplementProjectorInterfaceTitle("CourseState"));
        }
        finally
        {
            CultureInfo.CurrentUICulture = originalCulture;
        }
    }

    static Task<FixResult> ApplyFixAsync(string source) =>
        ApplyFixAsync(source, ProjectorCodeFixProvider.AddProjectorAttributeEquivalenceKey);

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
                action.EquivalenceKey?.StartsWith(ProjectorCodeFixProvider.ImplementProjectorInterfaceEquivalenceKeyPrefix, StringComparison.Ordinal) == true &&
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

        await new ProjectorCodeFixProvider().RegisterCodeFixesAsync(codeFixContext);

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
            .WithAnalyzers([new ProjectorAttributeAnalyzer()])
            .GetAnalyzerDiagnosticsAsync();

        return
        [
            .. diagnostics.Where(static diagnostic =>
                diagnostic.Id is DiagnosticDescriptors.MissingProjectorAttributeId or DiagnosticDescriptors.MissingProjectorInterfaceId)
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
