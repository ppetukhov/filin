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

public sealed class InvalidProjectorNameCodeFixTests
{
    [Theory]
    [InlineData(" Known ", "Known")]
    [InlineData("Known\u200B", "Known")]
    [InlineData("Known\tName", "KnownName")]
    public async Task ReplaceInvalidProjectorName_SanitizesValue(string rawName, string expectedName)
    {
        var source = $$"""
            using Filin;

            namespace Sample;

            [ProjectorId("{{rawName}}")]
            public sealed class KnownProjector;
            """;

        var result = await ApplyFixAsync(
            source,
            InvalidProjectorNameCodeFixProvider.ReplaceInvalidProjectorNameEquivalenceKey);

        Assert.Contains($"[ProjectorId(\"{expectedName}\")]", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task RemoveInvalidProjectorId_RemovesOnlyAttributeAndPreservesOtherAttributesAndDocumentation()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            /// <summary>
            /// A projector.
            /// </summary>
            [Obsolete]
            [ProjectorId("   ")]
            public sealed class KnownProjector;
            """;

        var result = await ApplyFixAsync(
            source,
            InvalidProjectorNameCodeFixProvider.RemoveProjectorIdAttributeEquivalenceKey);

        var text = NormalizeNewLines(result.Text);
        Assert.DoesNotContain("[ProjectorId", text, StringComparison.Ordinal);
        Assert.Contains("/// A projector.\n/// </summary>\n[Obsolete]\npublic sealed class KnownProjector", text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task EmptyProjectorName_OffersOnlyRemoveAction()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [ProjectorId("")]
            public sealed class KnownProjector;
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnostic = Assert.Single(await GetDiagnosticsAsync(document));
        var actions = await GetActionsAsync(document, diagnostic);

        var action = Assert.Single(actions);
        Assert.Equal(InvalidProjectorNameCodeFixProvider.RemoveProjectorIdAttributeEquivalenceKey, action.EquivalenceKey);
    }

    [Fact]
    public async Task VersionSuffixWithoutVersion_OffersMoveVersionAndRemove()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [ProjectorId("Known@1")]
            public sealed class KnownProjector;
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnostic = Assert.Single(await GetDiagnosticsAsync(document));
        var actions = await GetActionsAsync(document, diagnostic);

        Assert.Equal(2, actions.Count);
        Assert.Contains(actions, static action => action.EquivalenceKey == InvalidProjectorNameCodeFixProvider.RemoveProjectorIdAttributeEquivalenceKey);
        Assert.Contains(actions, static action => action.EquivalenceKey == InvalidProjectorNameCodeFixProvider.MoveProjectorVersionToArgumentEquivalenceKey);
    }

    [Fact]
    public async Task VersionSuffixWithoutVersion_MovesVersionToArgument()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [ProjectorId("Known@1")]
            public sealed class KnownProjector;
            """;

        var result = await ApplyFixAsync(
            source,
            InvalidProjectorNameCodeFixProvider.MoveProjectorVersionToArgumentEquivalenceKey);

        Assert.Contains("[ProjectorId(\"Known\", 1)]", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task VersionSuffixWithNamedProjectorName_MovesVersionToNamedArgument()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [ProjectorId(name: "Known@1")]
            public sealed class KnownProjector;
            """;

        var result = await ApplyFixAsync(
            source,
            InvalidProjectorNameCodeFixProvider.MoveProjectorVersionToArgumentEquivalenceKey);

        Assert.Contains("[ProjectorId(name: \"Known\", version: 1)]", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task VersionSuffixWithVersionArgument_ReportsNoDiagnostics()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [ProjectorId("Known@1", 0)]
            public sealed class KnownProjector;
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);

        Assert.Empty(await GetDiagnosticsAsync(document));
    }

    [Fact]
    public void FixableDiagnosticIds_MatchesInvalidProjectorNameDiagnostics()
    {
        var provider = new InvalidProjectorNameCodeFixProvider();
        var analyzer = new InvalidProjectorNameAnalyzer();

        Assert.Contains(DiagnosticDescriptors.InvalidProjectorNameId, provider.FixableDiagnosticIds);
        Assert.Contains(analyzer.SupportedDiagnostics, static diagnostic => diagnostic.Id == DiagnosticDescriptors.InvalidProjectorNameId);
    }

    [Theory]
    [InlineData("ru", "Удалить атрибут [ProjectorId]", "Заменить на имя проектора 'Known'", "Перенести версию в аргумент [ProjectorId]")]
    [InlineData("en", "Remove [ProjectorId] attribute", "Replace with projector name 'Known'", "Move version to the [ProjectorId] argument")]
    [InlineData("de", "Remove [ProjectorId] attribute", "Replace with projector name 'Known'", "Move version to the [ProjectorId] argument")]
    public void FixTitles_AreLocalizedWithEnglishFallback(
        string cultureName,
        string expectedRemoveTitle,
        string expectedReplaceTitle,
        string expectedMoveTitle)
    {
        var originalCulture = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);

            Assert.Equal(expectedRemoveTitle, Localization.RemoveInvalidProjectorIdTitle);
            Assert.Equal(expectedReplaceTitle, Localization.GetReplaceInvalidProjectorNameTitle("Known"));
            Assert.Equal(expectedMoveTitle, Localization.MoveProjectorVersionToArgumentTitle);
        }
        finally
        {
            CultureInfo.CurrentUICulture = originalCulture;
        }
    }

    [Fact]
    public async Task FixAll_ReplacesInvalidProjectorNames()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [ProjectorId(" First ")]
            public sealed class FirstProjector;

            [ProjectorId("Second\u200B")]
            public sealed class SecondProjector;
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnostics = await GetDiagnosticsAsync(document);

        Assert.Equal(2, diagnostics.Length);

        var changedDocument = await ApplyFixAllAsync(
            document,
            FixAllScope.Document,
            InvalidProjectorNameCodeFixProvider.ReplaceInvalidProjectorNameEquivalenceKey,
            diagnostics);
        var text = NormalizeNewLines((await changedDocument.GetTextAsync(TestContext.Current.CancellationToken)).ToString());

        Assert.Contains("[ProjectorId(\"First\")]", text, StringComparison.Ordinal);
        Assert.Contains("[ProjectorId(\"Second\")]", text, StringComparison.Ordinal);
        Assert.Empty(await GetDiagnosticsAsync(changedDocument));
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
        string equivalenceKey,
        ImmutableArray<Diagnostic> diagnostics)
    {
        var provider = new InvalidProjectorNameCodeFixProvider();
        var fixAllContext = new FixAllContext(
            document,
            provider,
            scope,
            equivalenceKey,
            [DiagnosticDescriptors.InvalidProjectorNameId],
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

        await new InvalidProjectorNameCodeFixProvider().RegisterCodeFixesAsync(codeFixContext);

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
            .WithAnalyzers([new InvalidProjectorNameAnalyzer()])
            .GetAnalyzerDiagnosticsAsync();

        return
        [
            .. diagnostics
                .Where(static diagnostic => diagnostic.Id == DiagnosticDescriptors.InvalidProjectorNameId)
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
