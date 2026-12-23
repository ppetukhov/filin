using System.Collections.Immutable;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace Filin.Generators.Tests;

static class QueryTagTestHelper
{
    internal static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(
        string source,
        DiagnosticAnalyzer analyzer,
        string diagnosticId,
        IEnumerable<MetadataReference>? references = null)
    {
        var compilation = GeneratorHarness.CreateCompilation(source);

        if (references is not null)
        {
            compilation = compilation.AddReferences(references);
        }

        Assert.Empty(compilation.GetDiagnostics().Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));

        var diagnostics = await compilation
            .WithAnalyzers([analyzer])
            .GetAnalyzerDiagnosticsAsync();

        return
        [
            .. diagnostics
                .Where(diagnostic => string.Equals(diagnostic.Id, diagnosticId, StringComparison.Ordinal))
                .OrderBy(static diagnostic => diagnostic.Location.SourceSpan.Start)
        ];
    }

    internal static PortableExecutableReference CreateReference(string source, string assemblyName)
    {
        var compilation = CSharpCompilation.Create(
            assemblyName,
            [CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Preview))],
            GeneratorHarness.MetadataReferences,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var stream = new MemoryStream();
        var result = compilation.Emit(stream);

        Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics));

        return MetadataReference.CreateFromImage(stream.ToArray());
    }

    internal static Document CreateDocument(AdhocWorkspace workspace, string source)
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

    internal static async Task<ImmutableArray<Diagnostic>> GetDiagnosticsAsync(
        Document document,
        DiagnosticAnalyzer analyzer,
        string diagnosticId)
    {
        var compilation = await document.Project.GetCompilationAsync()
            ?? throw new InvalidOperationException("Compilation was not created.");

        Assert.Empty(compilation.GetDiagnostics().Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));

        var diagnostics = await compilation
            .WithAnalyzers([analyzer])
            .GetAnalyzerDiagnosticsAsync();

        return
        [
            .. diagnostics
                .Where(diagnostic => string.Equals(diagnostic.Id, diagnosticId, StringComparison.Ordinal))
                .OrderBy(static diagnostic => diagnostic.Location.SourceSpan.Start)
        ];
    }

    internal static async Task<List<CodeAction>> GetActionsAsync(
        Document document,
        Diagnostic diagnostic,
        CodeFixProvider provider)
    {
        var actions = new List<CodeAction>();
        var codeFixContext = new CodeFixContext(
            document,
            diagnostic,
            (action, _) => actions.Add(action),
            TestContext.Current.CancellationToken);

        await provider.RegisterCodeFixesAsync(codeFixContext);

        return actions;
    }

    internal static async Task<FixResult> ApplyFixAsync(
        Document document,
        DiagnosticAnalyzer analyzer,
        string diagnosticId,
        CodeFixProvider provider,
        Func<CodeAction, bool> actionSelector)
    {
        var diagnostics = await GetDiagnosticsAsync(document, analyzer, diagnosticId);
        var diagnostic = Assert.Single(diagnostics);
        var actions = await GetActionsAsync(document, diagnostic, provider);
        var codeAction = actions.Single(actionSelector);
        var operations = await codeAction.GetOperationsAsync(TestContext.Current.CancellationToken);
        var changedSolution = operations.OfType<ApplyChangesOperation>().Single().ChangedSolution;
        var changedDocument = changedSolution.GetDocument(document.Id)
            ?? throw new InvalidOperationException("Fixed document was not found.");
        var text = (await changedDocument.GetTextAsync(TestContext.Current.CancellationToken)).ToString();
        var remainingDiagnostics = await GetDiagnosticsAsync(changedDocument, analyzer, diagnosticId);

        return new FixResult(text, remainingDiagnostics);
    }

    internal static async Task<FixResult> ApplyFixAllAsync(
        Document document,
        DiagnosticAnalyzer analyzer,
        string diagnosticId,
        CodeFixProvider provider,
        FixAllScope scope,
        string equivalenceKey)
    {
        var diagnostics = await GetDiagnosticsAsync(document, analyzer, diagnosticId);
        var fixAllContext = new FixAllContext(
            document,
            provider,
            scope,
            equivalenceKey,
            [diagnosticId],
            new DocumentDiagnosticProvider(diagnostics),
            TestContext.Current.CancellationToken);
        var fixAllProvider = provider.GetFixAllProvider()
            ?? throw new InvalidOperationException("Fix-all provider is not configured.");
        var codeAction = await fixAllProvider.GetFixAsync(fixAllContext);

        Assert.NotNull(codeAction);

        var operations = await codeAction.GetOperationsAsync(TestContext.Current.CancellationToken);
        var changedSolution = operations.OfType<ApplyChangesOperation>().Single().ChangedSolution;
        var changedDocument = changedSolution.GetDocument(document.Id)
            ?? throw new InvalidOperationException("Fixed document was not found.");
        var text = (await changedDocument.GetTextAsync(TestContext.Current.CancellationToken)).ToString();
        var remainingDiagnostics = await GetDiagnosticsAsync(changedDocument, analyzer, diagnosticId);

        return new FixResult(text, remainingDiagnostics);
    }

    internal static string NormalizeNewLines(string text) =>
        text.Replace("\r\n", "\n", StringComparison.Ordinal);

    internal sealed record FixResult(string Text, ImmutableArray<Diagnostic> RemainingDiagnostics);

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
