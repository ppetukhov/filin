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

public sealed class QueryEventTypesCodeFixTests
{
    const string Events = """
        [EventType("Known")]
        public sealed class Known;

        [EventType("OrderCreated", 1)]
        public sealed class OrderCreatedV1;

        [EventType("OrderCreated", 2)]
        public sealed class OrderCreatedV2;
        """;

    [Fact]
    public async Task RemoveLastValue_RemovesAttributeAndPreservesDocumentationAndOtherAttributes()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            /// <summary>
            /// Handles orders.
            /// </summary>
            [Obsolete]
            [QueryEventTypes("Missing")]
            public sealed class Projector;

            [EventType("Known")]
            public sealed class Known;
            """;

        var result = await ApplyFixAsync(
            source,
            action => action.EquivalenceKey == QueryEventTypesCodeFixProvider.RemoveQueryEventTypeEquivalenceKey);

        var text = NormalizeNewLines(result.Text);
        Assert.DoesNotContain("[QueryEventTypes", text, StringComparison.Ordinal);
        Assert.Contains("/// Handles orders.\n/// </summary>\n[Obsolete]\npublic sealed class Projector", text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task RemoveOneValue_KeepsQueryIdAndOtherEventTypes()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(1, "Known", "Missing")]
            public sealed class Projector;

            [EventType("Known")]
            public sealed class Known;
            """;

        var result = await ApplyFixAsync(
            source,
            action => action.EquivalenceKey == QueryEventTypesCodeFixProvider.RemoveQueryEventTypeEquivalenceKey);

        Assert.Contains("[QueryEventTypes(1, \"Known\")]", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task RemoveLastValueWithQueryId_RemovesWholeAttribute()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(1, "Missing")]
            public sealed class Projector;

            [EventType("Known")]
            public sealed class Known;
            """;

        var result = await ApplyFixAsync(
            source,
            action => action.EquivalenceKey == QueryEventTypesCodeFixProvider.RemoveQueryEventTypeEquivalenceKey);

        Assert.DoesNotContain("[QueryEventTypes", result.Text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task RemoveArrayElement_KeepsRemainingElements()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(1, new[] { "Known", "Missing" })]
            public sealed class Projector;

            [EventType("Known")]
            public sealed class Known;
            """;

        var result = await ApplyFixAsync(
            source,
            action => action.EquivalenceKey == QueryEventTypesCodeFixProvider.RemoveQueryEventTypeEquivalenceKey);

        Assert.Contains("\"Known\"", result.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("\"Missing\"", result.Text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task RemoveNamedArrayElement_KeepsRemainingElements()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(queryId: 1, eventTypes: new[] { "Known", "Missing" })]
            public sealed class Projector;

            [EventType("Known")]
            public sealed class Known;
            """;

        var result = await ApplyFixAsync(
            source,
            action => action.EquivalenceKey == QueryEventTypesCodeFixProvider.RemoveQueryEventTypeEquivalenceKey);

        var normalized = NormalizeNewLines(result.Text);
        Assert.Contains("queryId: 1", normalized, StringComparison.Ordinal);
        Assert.Contains("\"Known\"", normalized, StringComparison.Ordinal);
        Assert.DoesNotContain("\"Missing\"", normalized, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task RemoveExplicitArrayElement_KeepsRemainingElements()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(1, new string[] { "Known", "Missing" })]
            public sealed class Projector;

            [EventType("Known")]
            public sealed class Known;
            """;

        var result = await ApplyFixAsync(
            source,
            action => action.EquivalenceKey == QueryEventTypesCodeFixProvider.RemoveQueryEventTypeEquivalenceKey);

        Assert.Contains("\"Known\"", result.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("\"Missing\"", result.Text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task RemoveOnlyElementFromExplicitArray_RemovesWholeAttribute()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(1, new string[] { "Missing" })]
            public sealed class Projector;

            [EventType("Known")]
            public sealed class Known;
            """;

        var result = await ApplyFixAsync(
            source,
            action => action.EquivalenceKey == QueryEventTypesCodeFixProvider.RemoveQueryEventTypeEquivalenceKey);

        Assert.DoesNotContain("[QueryEventTypes", result.Text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task RemoveAttribute_KeepsOtherAttributeInSameList()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [Obsolete, QueryEventTypes("Missing")]
            public sealed class Projector;

            [EventType("Known")]
            public sealed class Known;
            """;

        var result = await ApplyFixAsync(
            source,
            action => action.EquivalenceKey == QueryEventTypesCodeFixProvider.RemoveQueryEventTypeEquivalenceKey);

        var normalized = NormalizeNewLines(result.Text);
        Assert.DoesNotContain("QueryEventTypes", normalized, StringComparison.Ordinal);
        Assert.Contains("[Obsolete]", normalized, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task ReplaceConstantExpression_WithCanonicalLiteral()
    {
        const string source = """
            using Filin;

            namespace Sample;

            public static class Names
            {
                public const string MissingEvent = "OrderCreated@3";
            }

            [QueryEventTypes(Names.MissingEvent)]
            public sealed class Projector;

            """ + Events;

        var result = await ApplyFixAsync(
            source,
            action => action.EquivalenceKey == QueryEventTypesCodeFixProvider.ReplaceQueryEventTypeEquivalenceKeyPrefix + "OrderCreated@2");

        Assert.Contains("[QueryEventTypes(\"OrderCreated@2\")]", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task WrongVersion_OffersAllDeclaredVersions()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("OrderCreated@3")]
            public sealed class Projector;

            """ + Events;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnostic = Assert.Single(await GetDiagnosticsAsync(document));
        var actions = await GetActionsAsync(document, diagnostic);

        Assert.Contains(actions, action => action.EquivalenceKey == QueryEventTypesCodeFixProvider.RemoveQueryEventTypeEquivalenceKey);
        Assert.Contains(actions, action => action.EquivalenceKey == QueryEventTypesCodeFixProvider.ReplaceQueryEventTypeEquivalenceKeyPrefix + "OrderCreated@1");
        Assert.Contains(actions, action => action.EquivalenceKey == QueryEventTypesCodeFixProvider.ReplaceQueryEventTypeEquivalenceKeyPrefix + "OrderCreated@2");
    }

    [Fact]
    public async Task ReplaceWithVersion_UpdatesCanonicalName()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("OrderCreated@3")]
            public sealed class Projector;

            """ + Events;

        var result = await ApplyFixAsync(
            source,
            action => action.EquivalenceKey == QueryEventTypesCodeFixProvider.ReplaceQueryEventTypeEquivalenceKeyPrefix + "OrderCreated@2");

        Assert.Contains("\"OrderCreated@2\"", result.Text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task VersionlessName_OffersDeclaredVersionedEvent()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("OrderCreated")]
            public sealed class Projector;

            """ + Events;

        var result = await ApplyFixAsync(
            source,
            action => action.EquivalenceKey == QueryEventTypesCodeFixProvider.ReplaceQueryEventTypeEquivalenceKeyPrefix + "OrderCreated@1");

        Assert.Contains("\"OrderCreated@1\"", result.Text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task Typo_OffersSimilarDeclaredNameWithVersion()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("OrderCreatd@2")]
            public sealed class Projector;

            """ + Events;

        var result = await ApplyFixAsync(
            source,
            action => action.EquivalenceKey == QueryEventTypesCodeFixProvider.ReplaceQueryEventTypeEquivalenceKeyPrefix + "OrderCreated@2");

        Assert.Contains("\"OrderCreated@2\"", result.Text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task ExplicitZeroVersion_SuggestsVersionlessDeclaredName()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("Known@0")]
            public sealed class Projector;

            [EventType("Known")]
            public sealed class Known;
            """;

        var result = await ApplyFixAsync(
            source,
            action => action.EquivalenceKey == QueryEventTypesCodeFixProvider.ReplaceQueryEventTypeEquivalenceKeyPrefix + "Known");

        Assert.Contains("[QueryEventTypes(\"Known\")]", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task UnrelatedName_OffersOnlyRemoveAction()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("CompletelyDifferent")]
            public sealed class Projector;

            [EventType("Known")]
            public sealed class Known;
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnostic = Assert.Single(await GetDiagnosticsAsync(document));
        var actions = await GetActionsAsync(document, diagnostic);

        var action = Assert.Single(actions);
        Assert.Equal(QueryEventTypesCodeFixProvider.RemoveQueryEventTypeEquivalenceKey, action.EquivalenceKey);
    }

    [Fact]
    public async Task SimilarNames_AreLimitedToThreeClosestCandidates()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("Alph")]
            public sealed class Projector;

            [EventType("Alpha")]
            public sealed class AlphaEvent;

            [EventType("Alphi")]
            public sealed class AlphiEvent;

            [EventType("Alpho")]
            public sealed class AlphoEvent;

            [EventType("Alphu")]
            public sealed class AlphuEvent;
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnostic = Assert.Single(await GetDiagnosticsAsync(document));
        var actions = await GetActionsAsync(document, diagnostic);
        var replacementKeys = actions
            .Where(static action => action.EquivalenceKey?.StartsWith(QueryEventTypesCodeFixProvider.ReplaceQueryEventTypeEquivalenceKeyPrefix, StringComparison.Ordinal) == true)
            .Select(static action => action.EquivalenceKey)
            .ToArray();

        Assert.Equal(
            [
                QueryEventTypesCodeFixProvider.ReplaceQueryEventTypeEquivalenceKeyPrefix + "Alpha",
                QueryEventTypesCodeFixProvider.ReplaceQueryEventTypeEquivalenceKeyPrefix + "Alphi",
                QueryEventTypesCodeFixProvider.ReplaceQueryEventTypeEquivalenceKeyPrefix + "Alpho"
            ],
            replacementKeys);
        Assert.Contains(actions, static action => action.EquivalenceKey == QueryEventTypesCodeFixProvider.RemoveQueryEventTypeEquivalenceKey);
    }

    [Fact]
    public async Task FixAll_RemovesInvalidValuesAcrossDocument()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("MissingOne")]
            public sealed class FirstProjector;

            [QueryEventTypes("MissingTwo")]
            public sealed class SecondProjector;

            [EventType("Known")]
            public sealed class Known;
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnostics = await GetDiagnosticsAsync(document);

        Assert.Equal(2, diagnostics.Length);

        var provider = new QueryEventTypesCodeFixProvider();
        var fixAllProvider = provider.GetFixAllProvider();
        var fixAllContext = new FixAllContext(
            document,
            provider,
            FixAllScope.Document,
            QueryEventTypesCodeFixProvider.RemoveQueryEventTypeEquivalenceKey,
            [DiagnosticDescriptors.UnknownQueryEventTypeId],
            new DocumentDiagnosticProvider(diagnostics),
            TestContext.Current.CancellationToken);
        var codeAction = await fixAllProvider.GetFixAsync(fixAllContext);

        Assert.NotNull(codeAction);

        var operations = await codeAction.GetOperationsAsync(TestContext.Current.CancellationToken);
        var changedSolution = operations.OfType<ApplyChangesOperation>().Single().ChangedSolution;
        var changedDocument = changedSolution.GetDocument(document.Id)
            ?? throw new InvalidOperationException("Fixed document was not found.");
        var text = NormalizeNewLines((await changedDocument.GetTextAsync(TestContext.Current.CancellationToken)).ToString());

        Assert.DoesNotContain("[QueryEventTypes", text, StringComparison.Ordinal);
        Assert.Contains("FirstProjector", text, StringComparison.Ordinal);
        Assert.Contains("SecondProjector", text, StringComparison.Ordinal);
        Assert.Empty(await GetDiagnosticsAsync(changedDocument));
    }

    [Fact]
    public async Task FixAll_RemovesMultipleInvalidValuesFromSameAttribute()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("MissingOne", "MissingTwo")]
            public sealed class Projector;

            [EventType("Known")]
            public sealed class Known;
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnostics = await GetDiagnosticsAsync(document);

        Assert.Equal(2, diagnostics.Length);

        var provider = new QueryEventTypesCodeFixProvider();
        var fixAllProvider = provider.GetFixAllProvider();
        var fixAllContext = new FixAllContext(
            document,
            provider,
            FixAllScope.Document,
            QueryEventTypesCodeFixProvider.RemoveQueryEventTypeEquivalenceKey,
            [DiagnosticDescriptors.UnknownQueryEventTypeId],
            new DocumentDiagnosticProvider(diagnostics),
            TestContext.Current.CancellationToken);
        var codeAction = await fixAllProvider.GetFixAsync(fixAllContext);

        Assert.NotNull(codeAction);

        var operations = await codeAction.GetOperationsAsync(TestContext.Current.CancellationToken);
        var changedSolution = operations.OfType<ApplyChangesOperation>().Single().ChangedSolution;
        var changedDocument = changedSolution.GetDocument(document.Id)
            ?? throw new InvalidOperationException("Fixed document was not found.");
        var text = NormalizeNewLines((await changedDocument.GetTextAsync(TestContext.Current.CancellationToken)).ToString());

        Assert.DoesNotContain("[QueryEventTypes", text, StringComparison.Ordinal);
        Assert.Contains("public sealed class Projector", text, StringComparison.Ordinal);
        Assert.Empty(await GetDiagnosticsAsync(changedDocument));
    }

    [Theory]
    [InlineData(FixAllScope.Document)]
    [InlineData(FixAllScope.Project)]
    [InlineData(FixAllScope.Solution)]
    public async Task FixAll_ReplacesMultipleValuesInSameAttributeAcrossScopes(FixAllScope scope)
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("OrderCreated@3", "OrderCreated@4")]
            public sealed class Projector;

            """ + Events;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnostics = await GetDiagnosticsAsync(document);

        Assert.Equal(2, diagnostics.Length);

        var provider = new QueryEventTypesCodeFixProvider();
        var fixAllProvider = provider.GetFixAllProvider();
        var fixAllContext = new FixAllContext(
            document,
            provider,
            scope,
            QueryEventTypesCodeFixProvider.ReplaceQueryEventTypeEquivalenceKeyPrefix + "OrderCreated@2",
            [DiagnosticDescriptors.UnknownQueryEventTypeId],
            new DocumentDiagnosticProvider(diagnostics),
            TestContext.Current.CancellationToken);
        var codeAction = await fixAllProvider.GetFixAsync(fixAllContext);

        Assert.NotNull(codeAction);
        Assert.Equal("Use event type 'OrderCreated@2'", codeAction.Title);

        var operations = await codeAction.GetOperationsAsync(TestContext.Current.CancellationToken);
        var changedSolution = operations.OfType<ApplyChangesOperation>().Single().ChangedSolution;
        var changedDocument = changedSolution.GetDocument(document.Id)
            ?? throw new InvalidOperationException("Fixed document was not found.");
        var text = NormalizeNewLines((await changedDocument.GetTextAsync(TestContext.Current.CancellationToken)).ToString());

        Assert.Contains("[QueryEventTypes(\"OrderCreated@2\", \"OrderCreated@2\")]", text, StringComparison.Ordinal);
        Assert.Empty(await GetDiagnosticsAsync(changedDocument));
    }

    [Fact]
    public async Task FixAll_ReturnsNullForUnsupportedEquivalenceKey()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("Missing")]
            public sealed class Projector;

            [EventType("Known")]
            public sealed class Known;
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnostics = await GetDiagnosticsAsync(document);
        var provider = new QueryEventTypesCodeFixProvider();
        var fixAllContext = new FixAllContext(
            document,
            provider,
            FixAllScope.Document,
            "Unsupported",
            [DiagnosticDescriptors.UnknownQueryEventTypeId],
            new DocumentDiagnosticProvider(diagnostics),
            TestContext.Current.CancellationToken);

        Assert.Null(await provider.GetFixAllProvider().GetFixAsync(fixAllContext));
    }

    [Fact]
    public async Task FixAll_ReturnsNullWhenNoDiagnosticsMatch()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("Known")]
            public sealed class Known;
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var provider = new QueryEventTypesCodeFixProvider();
        var fixAllContext = new FixAllContext(
            document,
            provider,
            FixAllScope.Document,
            QueryEventTypesCodeFixProvider.RemoveQueryEventTypeEquivalenceKey,
            [DiagnosticDescriptors.UnknownQueryEventTypeId],
            new DocumentDiagnosticProvider([]),
            TestContext.Current.CancellationToken);

        Assert.Null(await provider.GetFixAllProvider().GetFixAsync(fixAllContext));
    }

    [Fact]
    public void FixAllProvider_HandlesOverlappingAttributeEdits()
    {
        var provider = new QueryEventTypesCodeFixProvider();
        var fixAllProvider = provider.GetFixAllProvider();

        Assert.IsType<QueryEventTypesFixAllProvider>(fixAllProvider);
        Assert.Equal(
            [FixAllScope.Document, FixAllScope.Project, FixAllScope.Solution],
            fixAllProvider.GetSupportedFixAllScopes().ToArray());
    }

    [Fact]
    public void FixableDiagnosticIds_MatchesQueryEventTypeDiagnostics()
    {
        var provider = new QueryEventTypesCodeFixProvider();
        var analyzer = new QueryEventTypesAnalyzer();

        Assert.Equal([DiagnosticDescriptors.UnknownQueryEventTypeId], provider.FixableDiagnosticIds);
        Assert.Contains(analyzer.SupportedDiagnostics, static diagnostic => diagnostic.Id == DiagnosticDescriptors.UnknownQueryEventTypeId);
    }

    [Theory]
    [InlineData("ru", "Удалить неверный тип события из [QueryEventTypes]", "Использовать тип события 'Known@1'")]
    [InlineData("en", "Remove invalid event type from [QueryEventTypes]", "Use event type 'Known@1'")]
    [InlineData("de", "Remove invalid event type from [QueryEventTypes]", "Use event type 'Known@1'")]
    public void FixTitles_AreLocalizedWithEnglishFallback(
        string cultureName,
        string expectedRemoveTitle,
        string expectedReplaceTitle)
    {
        var originalCulture = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);

            Assert.Equal(expectedRemoveTitle, Localization.RemoveQueryEventTypeTitle);
            Assert.Equal(expectedReplaceTitle, Localization.GetReplaceQueryEventTypeTitle("Known@1"));
        }
        finally
        {
            CultureInfo.CurrentUICulture = originalCulture;
        }
    }

    [Fact]
    public async Task UnknownSpacedName_OffersExactDeclaredNameWithWhitespaceAndAt()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("Course Renamed")]
            public sealed class Projector;

            [EventType("Course Renamed", 1)]
            public sealed class CourseRenamedV1;
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnostic = Assert.Single(await GetDiagnosticsAsync(document));
        var actions = await GetActionsAsync(document, diagnostic);

        Assert.Contains(actions, static action =>
            action.EquivalenceKey == QueryEventTypesCodeFixProvider.ReplaceQueryEventTypeEquivalenceKeyPrefix + "Course Renamed@1");
    }

    static string NormalizeNewLines(string text) => text.Replace("\r\n", "\n", StringComparison.Ordinal);

    static async Task<FixResult> ApplyFixAsync(string source, Func<CodeAction, bool> actionSelector)
    {
        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnostics = await GetDiagnosticsAsync(document);
        var diagnostic = Assert.Single(diagnostics);
        var actions = await GetActionsAsync(document, diagnostic);
        var codeAction = actions.Single(actionSelector);
        var operations = await codeAction.GetOperationsAsync(TestContext.Current.CancellationToken);
        var changedSolution = operations.OfType<ApplyChangesOperation>().Single().ChangedSolution;
        var changedDocument = changedSolution.GetDocument(document.Id)
            ?? throw new InvalidOperationException("Fixed document was not found.");
        var text = (await changedDocument.GetTextAsync(TestContext.Current.CancellationToken)).ToString();
        var remainingDiagnostics = await GetDiagnosticsAsync(changedDocument);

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

        await new QueryEventTypesCodeFixProvider().RegisterCodeFixesAsync(codeFixContext);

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
            .WithAnalyzers([new QueryEventTypesAnalyzer()])
            .GetAnalyzerDiagnosticsAsync();

        return [.. diagnostics.Where(static diagnostic => diagnostic.Id == DiagnosticDescriptors.UnknownQueryEventTypeId)];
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
