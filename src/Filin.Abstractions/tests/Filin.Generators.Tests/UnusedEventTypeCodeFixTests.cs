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

public sealed class UnusedEventTypeCodeFixTests
{
    [Fact]
    public async Task UnusedEventType_RemovesWholeAttribute()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("Unused")]
            public sealed class UnusedEvent;
            """;

        var result = await ApplyFixAsync(source, UnusedEventTypeCodeFixProvider.RemoveUnusedEventTypeAttributeEquivalenceKey);

        Assert.DoesNotContain("[EventType", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Contains("public sealed class UnusedEvent;", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task UnusedEventTypeInAttributeList_RemovesOnlyTargetAttribute()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [System.Obsolete("old"), EventType("Unused")]
            public sealed class UnusedEvent;
            """;

        var result = await ApplyFixAsync(source, UnusedEventTypeCodeFixProvider.RemoveUnusedEventTypeAttributeEquivalenceKey);
        var text = NormalizeNewLines(result.Text);

        Assert.DoesNotContain("EventType(\"Unused\")", text, StringComparison.Ordinal);
        Assert.Contains("[System.Obsolete(\"old\")]", text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task UnusedEventTypePreservesRemainingAttributeListsAndTrivia()
    {
        const string source = """
            using Filin;

            namespace Sample;

            // keep this comment
            [EventType("Unused")]
            [System.Obsolete]
            public sealed class UnusedEvent;
            """;

        var result = await ApplyFixAsync(source, UnusedEventTypeCodeFixProvider.RemoveUnusedEventTypeAttributeEquivalenceKey);
        var text = NormalizeNewLines(result.Text);

        Assert.DoesNotContain("EventType(\"Unused\")", text, StringComparison.Ordinal);
        Assert.Contains("// keep this comment", text, StringComparison.Ordinal);
        Assert.Contains("[System.Obsolete]", text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task FixAll_RemovesOnlyUnusedEventTypeAttributes()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("Used")]
            public sealed class UsedEvent;

            [QueryEventTypes("Used")]
            public sealed class Projector;

            [EventType("Unused1")]
            public sealed class UnusedEvent1;

            [EventType("Unused2", 1)]
            public sealed class UnusedEvent2;
            """;
        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnostics = await GetDiagnosticsAsync(document);

        Assert.Equal(2, diagnostics.Length);

        var changedDocument = await ApplyFixAllAsync(document, FixAllScope.Document, diagnostics);
        var text = NormalizeNewLines((await changedDocument.GetTextAsync(TestContext.Current.CancellationToken)).ToString());

        Assert.Contains("[EventType(\"Used\")]", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Unused1", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Unused2", text, StringComparison.Ordinal);
        Assert.Empty(await GetDiagnosticsAsync(changedDocument));
    }

    [Fact]
    public void FixableDiagnosticIds_MatchesUnusedEventTypeDiagnostics()
    {
        var provider = new UnusedEventTypeCodeFixProvider();
        var analyzer = new UnusedEventTypeAnalyzer();

        Assert.Contains(DiagnosticDescriptors.UnusedEventTypeId, provider.FixableDiagnosticIds);
        Assert.Contains(analyzer.SupportedDiagnostics, static diagnostic => diagnostic.Id == DiagnosticDescriptors.UnusedEventTypeId);
    }

    [Theory]
    [InlineData("ru", "Удалить атрибут [EventType]")]
    [InlineData("en", "Remove [EventType] attribute")]
    [InlineData("de", "Remove [EventType] attribute")]
    public async Task CodeActionTitle_IsLocalizedWithEnglishFallback(string cultureName, string expectedTitle)
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("Unused")]
            public sealed class UnusedEvent;
            """;
        var originalCulture = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);

            using var workspace = new AdhocWorkspace();
            var document = CreateDocument(workspace, source);
            var diagnostic = Assert.Single(await GetDiagnosticsAsync(document));
            var actions = await GetActionsAsync(document, diagnostic);

            Assert.Equal(expectedTitle, Assert.Single(actions).Title);
        }
        finally
        {
            CultureInfo.CurrentUICulture = originalCulture;
        }
    }

    static string NormalizeNewLines(string text) => text.Replace("\r\n", "\n", StringComparison.Ordinal);

    static async Task<FixResult> ApplyFixAsync(string source, string equivalenceKey)
    {
        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnostic = Assert.Single(await GetDiagnosticsAsync(document));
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
        var provider = new UnusedEventTypeCodeFixProvider();
        var fixAllContext = new FixAllContext(
            document,
            provider,
            scope,
            UnusedEventTypeCodeFixProvider.RemoveUnusedEventTypeAttributeEquivalenceKey,
            [DiagnosticDescriptors.UnusedEventTypeId],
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

        await new UnusedEventTypeCodeFixProvider().RegisterCodeFixesAsync(codeFixContext);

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
            .WithAnalyzers([new UnusedEventTypeAnalyzer()])
            .GetAnalyzerDiagnosticsAsync();

        return
        [
            .. diagnostics
                .Where(static diagnostic => diagnostic.Id == DiagnosticDescriptors.UnusedEventTypeId)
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
            Task.FromResult<IEnumerable<Diagnostic>>([]);
    }
}
