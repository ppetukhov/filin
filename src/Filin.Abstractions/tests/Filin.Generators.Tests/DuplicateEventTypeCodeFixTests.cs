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

public sealed class DuplicateEventTypeCodeFixTests
{
    [Fact]
    public async Task MissingVersion_AddsNextFreeVersion()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("SameEvent")]
            public sealed class FirstEvent;

            [EventType("SameEvent")]
            public sealed class SecondEvent;
            """;

        var result = await ApplyFixAsync(
            source,
            DuplicateEventTypeCodeFixProvider.IncreaseEventTypeVersionEquivalenceKey,
            diagnosticIndex: 1);

        Assert.Contains("[EventType(\"SameEvent\", 1)]", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task ExplicitVersion_IncrementsAndSkipsOccupiedVersions()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("SameEvent", 1)]
            public sealed class FirstEvent;

            [EventType("SameEvent", 1)]
            public sealed class SecondEvent;

            [EventType("SameEvent", 2)]
            public sealed class ThirdEvent;
            """;

        var result = await ApplyFixAsync(
            source,
            DuplicateEventTypeCodeFixProvider.IncreaseEventTypeVersionEquivalenceKey,
            diagnosticIndex: 0);

        Assert.Contains("[EventType(\"SameEvent\", 3)]", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task NamedArguments_AddsNamedVersion()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType(eventType: "SameEvent")]
            public sealed class FirstEvent;

            [EventType(eventType: "SameEvent")]
            public sealed class SecondEvent;
            """;

        var result = await ApplyFixAsync(
            source,
            DuplicateEventTypeCodeFixProvider.IncreaseEventTypeVersionEquivalenceKey,
            diagnosticIndex: 1);

        Assert.Contains("[EventType(eventType: \"SameEvent\", version: 1)]", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task CommentsAndTrivia_ArePreserved()
    {
        const string source = """
            using Filin;

            namespace Sample;

            // keep this comment
            [EventType("SameEvent")]
            public sealed class FirstEvent;

            // and this one
            [EventType("SameEvent")]
            public sealed class SecondEvent;
            """;

        var result = await ApplyFixAsync(
            source,
            DuplicateEventTypeCodeFixProvider.IncreaseEventTypeVersionEquivalenceKey,
            diagnosticIndex: 1);
        var text = NormalizeNewLines(result.Text);

        Assert.Contains("// keep this comment", text, StringComparison.Ordinal);
        Assert.Contains("// and this one", text, StringComparison.Ordinal);
        Assert.Contains("[EventType(\"SameEvent\", 1)]", text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task MaxVersion_OffersNoCodeFix()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("SameEvent", 4294967295)]
            public sealed class FirstEvent;

            [EventType("SameEvent", 4294967295)]
            public sealed class SecondEvent;
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnostic = (await GetDiagnosticsAsync(document))[0];
        var actions = await GetActionsAsync(document, diagnostic);

        Assert.Empty(actions);
    }

    [Theory]
    [InlineData(FixAllScope.Document)]
    [InlineData(FixAllScope.Project)]
    [InlineData(FixAllScope.Solution)]
    public async Task FixAll_AssignsDistinctVersions(FixAllScope scope)
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("SameEvent")]
            public sealed class FirstEvent;

            [EventType("SameEvent")]
            public sealed class SecondEvent;

            [EventType("SameEvent")]
            public sealed class ThirdEvent;
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnostics = await GetDiagnosticsAsync(document);

        Assert.Equal(3, diagnostics.Length);

        var changedDocument = await ApplyFixAllAsync(document, scope, diagnostics);
        var text = NormalizeNewLines((await changedDocument.GetTextAsync(TestContext.Current.CancellationToken)).ToString());

        Assert.Contains("[EventType(\"SameEvent\", 3)]", text, StringComparison.Ordinal);
        Assert.Contains("[EventType(\"SameEvent\", 2)]", text, StringComparison.Ordinal);
        Assert.Contains("[EventType(\"SameEvent\", 1)]", text, StringComparison.Ordinal);
        Assert.Empty(await GetDiagnosticsAsync(changedDocument));
    }

    [Fact]
    public void FixableDiagnosticIds_MatchesDuplicateEventTypeDiagnostics()
    {
        var provider = new DuplicateEventTypeCodeFixProvider();
        var analyzer = new DuplicateEventTypeAnalyzer();

        Assert.Contains(DiagnosticDescriptors.DuplicateEventTypeId, provider.FixableDiagnosticIds);
        Assert.Contains(analyzer.SupportedDiagnostics, static diagnostic => diagnostic.Id == DiagnosticDescriptors.DuplicateEventTypeId);
    }

    [Theory]
    [InlineData("ru", "Увеличить версию до 1")]
    [InlineData("en", "Increase version to 1")]
    [InlineData("de", "Increase version to 1")]
    public async Task CodeActionTitle_IsLocalizedWithEnglishFallback(string cultureName, string expectedTitle)
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("SameEvent")]
            public sealed class FirstEvent;

            [EventType("SameEvent")]
            public sealed class SecondEvent;
            """;
        var originalCulture = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);

            using var workspace = new AdhocWorkspace();
            var document = CreateDocument(workspace, source);
            var diagnostic = (await GetDiagnosticsAsync(document))[1];
            var actions = await GetActionsAsync(document, diagnostic);

            Assert.Equal(expectedTitle, Assert.Single(actions).Title);
        }
        finally
        {
            CultureInfo.CurrentUICulture = originalCulture;
        }
    }

    static string NormalizeNewLines(string text) => text.Replace("\r\n", "\n", StringComparison.Ordinal);

    static async Task<FixResult> ApplyFixAsync(string source, string equivalenceKey, int diagnosticIndex)
    {
        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnostic = (await GetDiagnosticsAsync(document))[diagnosticIndex];
        var actions = await GetActionsAsync(document, diagnostic);
        var codeAction = actions.Single(action => action.EquivalenceKey == equivalenceKey);
        var operations = await codeAction.GetOperationsAsync(TestContext.Current.CancellationToken);
        var changedSolution = operations.OfType<ApplyChangesOperation>().Single().ChangedSolution;
        var changedDocument = changedSolution.GetDocument(document.Id)
            ?? throw new InvalidOperationException("Fixed document was not found.");
        var text = (await changedDocument.GetTextAsync(TestContext.Current.CancellationToken)).ToString();
        var remainingDiagnostics = await GetDiagnosticsAsync(changedDocument);

        return new FixResult(text, remainingDiagnostics);
    }

    static async Task<Document> ApplyFixAllAsync(
        Document document,
        FixAllScope scope,
        ImmutableArray<Diagnostic> diagnostics)
    {
        var provider = new DuplicateEventTypeCodeFixProvider();
        var fixAllContext = new FixAllContext(
            document,
            provider,
            scope,
            DuplicateEventTypeCodeFixProvider.IncreaseEventTypeVersionEquivalenceKey,
            [DiagnosticDescriptors.DuplicateEventTypeId],
            new DocumentDiagnosticProvider(diagnostics),
            TestContext.Current.CancellationToken);
        var codeAction = await provider.GetFixAllProvider().GetFixAsync(fixAllContext);

        Assert.NotNull(codeAction);

        var operations = await codeAction.GetOperationsAsync(TestContext.Current.CancellationToken);
        var changedSolution = operations.OfType<ApplyChangesOperation>().Single().ChangedSolution;

        return changedSolution.GetDocument(document.Id)
            ?? throw new InvalidOperationException("Fixed document was not found.");
    }

    static async Task<List<CodeAction>> GetActionsAsync(Document document, Diagnostic diagnostic)
    {
        var actions = new List<CodeAction>();
        var codeFixContext = new CodeFixContext(
            document,
            diagnostic,
            (action, _) => actions.Add(action),
            TestContext.Current.CancellationToken);

        await new DuplicateEventTypeCodeFixProvider().RegisterCodeFixesAsync(codeFixContext);

        return actions;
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
            .WithAnalyzers([new DuplicateEventTypeAnalyzer()])
            .GetAnalyzerDiagnosticsAsync();

        return
        [
            .. diagnostics
                .Where(static diagnostic => diagnostic.Id == DiagnosticDescriptors.DuplicateEventTypeId)
                .OrderBy(static diagnostic => diagnostic.Location.SourceSpan.Start)
        ];
    }

    sealed record FixResult(string Text, ImmutableArray<Diagnostic> RemainingDiagnostics);

    sealed class DocumentDiagnosticProvider(ImmutableArray<Diagnostic> diagnostics) : FixAllContext.DiagnosticProvider
    {
        public override Task<IEnumerable<Diagnostic>> GetAllDiagnosticsAsync(Project project, CancellationToken cancellationToken) =>
            Task.FromResult<IEnumerable<Diagnostic>>(diagnostics);

        public override Task<IEnumerable<Diagnostic>> GetDocumentDiagnosticsAsync(Document document, CancellationToken cancellationToken) =>
            Task.FromResult<IEnumerable<Diagnostic>>(diagnostics);

        public override Task<IEnumerable<Diagnostic>> GetProjectDiagnosticsAsync(Project project, CancellationToken cancellationToken) =>
            Task.FromResult<IEnumerable<Diagnostic>>(diagnostics);
    }
}
