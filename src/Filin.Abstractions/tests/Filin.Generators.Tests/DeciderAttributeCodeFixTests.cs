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
            DeciderAttributeCodeFixProvider.EquivalenceKey,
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

        Assert.Equal(
            provider.FixableDiagnosticIds,
            analyzer.SupportedDiagnostics.Select(static diagnostic => diagnostic.Id).ToImmutableArray());
    }

    [Theory]
    [InlineData("ru", "Добавить атрибут [Decider]")]
    [InlineData("en", "Add [Decider] attribute")]
    [InlineData("de", "Add [Decider] attribute")]
    public void FixTitle_IsLocalizedWithEnglishFallback(string cultureName, string expectedTitle)
    {
        var originalCulture = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);

            Assert.Equal(expectedTitle, Localization.AddDeciderAttributeTitle);
        }
        finally
        {
            CultureInfo.CurrentUICulture = originalCulture;
        }
    }

    static async Task<FixResult> ApplyFixAsync(string source)
    {
        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnostics = await GetDiagnosticsAsync(document);

        Assert.Single(diagnostics);

        var actions = new List<CodeAction>();
        var codeFixContext = new CodeFixContext(
            document,
            diagnostics.Single(),
            (action, _) => actions.Add(action),
            CancellationToken.None);

        await new DeciderAttributeCodeFixProvider().RegisterCodeFixesAsync(codeFixContext);

        var codeAction = Assert.Single(actions);
        var operations = await codeAction.GetOperationsAsync(CancellationToken.None);
        var changedSolution = operations.OfType<ApplyChangesOperation>().Single().ChangedSolution;
        var changedDocument = changedSolution.GetDocument(document.Id)
            ?? throw new InvalidOperationException("Fixed document was not found.");
        var text = (await changedDocument.GetTextAsync()).ToString();
        var remainingDiagnostics = await GetDiagnosticsAsync(changedDocument);

        return new FixResult(text, remainingDiagnostics);
    }

    static Document CreateDocument(AdhocWorkspace workspace, string source)
    {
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

    static async Task<ImmutableArray<Diagnostic>> GetDiagnosticsAsync(Document document)
    {
        var compilation = await document.Project.GetCompilationAsync()
            ?? throw new InvalidOperationException("Compilation was not created.");

        Assert.Empty(compilation.GetDiagnostics().Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));

        var diagnostics = await compilation
            .WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(new DeciderAttributeAnalyzer()))
            .GetAnalyzerDiagnosticsAsync();

        return [.. diagnostics.Where(static diagnostic => diagnostic.Id == DiagnosticDescriptors.MissingDeciderAttributeId)];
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
