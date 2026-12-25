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

public sealed class InvalidEventTypeNameCodeFixTests
{
    [Fact]
    public async Task WhitespaceInQueryEventValue_OffersReplaceWithDeclaredNameAndRemove()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(" Known ")]
            public sealed class Projector;

            [EventType("Known")]
            public sealed class Known;
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnostic = Assert.Single(await GetDiagnosticsAsync(document));
        var actions = await GetActionsAsync(document, diagnostic);

        Assert.Equal(2, actions.Count);
        Assert.Contains(actions, static action => action.EquivalenceKey == QueryEventTypesCodeFixProvider.RemoveQueryEventTypeEquivalenceKey);
        Assert.Contains(actions, static action => action.EquivalenceKey == QueryEventTypesCodeFixProvider.ReplaceQueryEventTypeEquivalenceKeyPrefix + "Known");
    }

    [Fact]
    public async Task ReplaceWhitespaceInQueryEventValue_UsesDeclaredCanonicalName()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(" Known ")]
            public sealed class Projector;

            [EventType("Known")]
            public sealed class Known;
            """;

        var result = await ApplyFixAsync(
            source,
            QueryEventTypesCodeFixProvider.ReplaceQueryEventTypeEquivalenceKeyPrefix + "Known");

        Assert.Contains("[QueryEventTypes(\"Known\")]", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task WhitespaceInQueryEventValue_WithoutDeclaredCandidate_OffersOnlyRemove()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(" Unknown ")]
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
    public async Task EmptyQueryEventValue_RemoveDeletesWholeAttribute()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("")]
            public sealed class Projector;

            [EventType("Known")]
            public sealed class Known;
            """;

        var result = await ApplyFixAsync(
            source,
            QueryEventTypesCodeFixProvider.RemoveQueryEventTypeEquivalenceKey);

        Assert.DoesNotContain("[QueryEventTypes", result.Text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task EventTypeWithOuterWhitespace_OffersReplaceAndRemove()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType(" Known ")]
            public sealed class Known;
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnostic = Assert.Single(await GetDiagnosticsAsync(document));
        var actions = await GetActionsAsync(document, diagnostic);

        Assert.Equal(2, actions.Count);
        Assert.Contains(actions, static action => action.EquivalenceKey == InvalidEventTypeNameCodeFixProvider.RemoveEventTypeAttributeEquivalenceKey);
        Assert.Contains(actions, static action => action.EquivalenceKey == QueryEventTypesCodeFixProvider.ReplaceQueryEventTypeEquivalenceKeyPrefix + "Known");
    }

    [Fact]
    public async Task EventTypeWithOuterWhitespace_ReplacesWithTrimmedName()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType(" Known ")]
            public sealed class Known;
            """;

        var result = await ApplyFixAsync(
            source,
            QueryEventTypesCodeFixProvider.ReplaceQueryEventTypeEquivalenceKeyPrefix + "Known");

        Assert.Contains("[EventType(\"Known\")]", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task EventTypeWithInternalWhitespace_ReplacesWithWhitespaceRemovedName()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("Known Event")]
            public sealed class KnownEvent;
            """;

        var result = await ApplyFixAsync(
            source,
            QueryEventTypesCodeFixProvider.ReplaceQueryEventTypeEquivalenceKeyPrefix + "KnownEvent");

        Assert.Contains("[EventType(\"KnownEvent\")]", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task NullEventTypeName_OnlyRemoveActionDeletesAttribute()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType(null)]
            public sealed class NullEvent;
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnostic = Assert.Single(await GetDiagnosticsAsync(document));
        var actions = await GetActionsAsync(document, diagnostic);

        var action = Assert.Single(actions);
        Assert.Equal(InvalidEventTypeNameCodeFixProvider.RemoveEventTypeAttributeEquivalenceKey, action.EquivalenceKey);

        var result = await ApplyFixAsync(
            source,
            InvalidEventTypeNameCodeFixProvider.RemoveEventTypeAttributeEquivalenceKey);

        Assert.DoesNotContain("[EventType", result.Text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task NullQueryEventValue_RemoveDeletesWholeAttribute()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(new string[] { null })]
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

        var result = await ApplyFixAsync(
            source,
            QueryEventTypesCodeFixProvider.RemoveQueryEventTypeEquivalenceKey);

        Assert.DoesNotContain("[QueryEventTypes", result.Text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task InternalWhitespaceInQueryEventValue_ReplacesWithDeclaredNameWithoutWhitespace()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("Known Event")]
            public sealed class Projector;

            [EventType("KnownEvent")]
            public sealed class KnownEvent;
            """;

        var result = await ApplyFixAsync(
            source,
            QueryEventTypesCodeFixProvider.ReplaceQueryEventTypeEquivalenceKeyPrefix + "KnownEvent");

        Assert.Contains("[QueryEventTypes(\"KnownEvent\")]", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task EmptyEventTypeName_OnlyRemoveActionDeletesAttributeAndPreservesOtherTrivia()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            /// <summary>
            /// An event declaration.
            /// </summary>
            [Obsolete]
            [EventType("")]
            public sealed class InvalidEvent;
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnostic = Assert.Single(await GetDiagnosticsAsync(document));
        var actions = await GetActionsAsync(document, diagnostic);

        var action = Assert.Single(actions);
        Assert.Equal(InvalidEventTypeNameCodeFixProvider.RemoveEventTypeAttributeEquivalenceKey, action.EquivalenceKey);

        var result = await ApplyFixAsync(
            source,
            InvalidEventTypeNameCodeFixProvider.RemoveEventTypeAttributeEquivalenceKey);
        var text = NormalizeNewLines(result.Text);

        Assert.DoesNotContain("[EventType", text, StringComparison.Ordinal);
        Assert.Contains("/// An event declaration.\n/// </summary>\n[Obsolete]\npublic sealed class InvalidEvent", text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task FixAll_RemovesInvalidEventTypeAttributesAcrossDocument()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("")]
            public sealed class FirstEvent;

            [EventType("   ")]
            public sealed class SecondEvent;
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnostics = await GetDiagnosticsAsync(document);

        Assert.Equal(2, diagnostics.Length);

        var changedDocument = await ApplyFixAllAsync(
            document,
            FixAllScope.Document,
            InvalidEventTypeNameCodeFixProvider.RemoveEventTypeAttributeEquivalenceKey,
            diagnostics);
        var text = NormalizeNewLines((await changedDocument.GetTextAsync(TestContext.Current.CancellationToken)).ToString());

        Assert.DoesNotContain("[EventType", text, StringComparison.Ordinal);
        Assert.Contains("FirstEvent", text, StringComparison.Ordinal);
        Assert.Contains("SecondEvent", text, StringComparison.Ordinal);
        Assert.Empty(await GetDiagnosticsAsync(changedDocument));
    }

    [Fact]
    public async Task FixAll_RemovesInvalidQueryEventValues()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(" ", "")]
            public sealed class Projector;

            [EventType("Known")]
            public sealed class Known;
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnostics = await GetDiagnosticsAsync(document);

        Assert.Equal(2, diagnostics.Length);

        var changedDocument = await ApplyFixAllAsync(
            document,
            FixAllScope.Document,
            QueryEventTypesCodeFixProvider.RemoveQueryEventTypeEquivalenceKey,
            diagnostics);
        var text = NormalizeNewLines((await changedDocument.GetTextAsync(TestContext.Current.CancellationToken)).ToString());

        Assert.DoesNotContain("[QueryEventTypes", text, StringComparison.Ordinal);
        Assert.Empty(await GetDiagnosticsAsync(changedDocument));
    }

    [Theory]
    [InlineData(FixAllScope.Document)]
    [InlineData(FixAllScope.Project)]
    [InlineData(FixAllScope.Solution)]
    public async Task FixAll_ReplacesInvalidNamesAcrossEventTypeAndQueryAttributes(FixAllScope scope)
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType(" Known ")]
            public sealed class Known;

            [QueryEventTypes(" Known ")]
            public sealed class Projector;
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnostics = await GetDiagnosticsAsync(document);

        Assert.Equal(2, diagnostics.Length);

        var changedDocument = await ApplyFixAllAsync(
            document,
            scope,
            QueryEventTypesCodeFixProvider.ReplaceQueryEventTypeEquivalenceKeyPrefix + "Known",
            diagnostics);
        var text = NormalizeNewLines((await changedDocument.GetTextAsync(TestContext.Current.CancellationToken)).ToString());

        Assert.Contains("[EventType(\"Known\")]", text, StringComparison.Ordinal);
        Assert.Contains("[QueryEventTypes(\"Known\")]", text, StringComparison.Ordinal);
        Assert.Empty(await GetDiagnosticsAsync(changedDocument));
    }

    [Fact]
    public void FixableDiagnosticIds_MatchesInvalidNameDiagnostics()
    {
        var provider = new InvalidEventTypeNameCodeFixProvider();
        var queryAnalyzer = new QueryEventTypesAnalyzer();
        var declarationAnalyzer = new EventTypeDeclarationAnalyzer();

        Assert.Contains(DiagnosticDescriptors.InvalidEventTypeNameId, provider.FixableDiagnosticIds);
        Assert.Contains(queryAnalyzer.SupportedDiagnostics, static diagnostic => diagnostic.Id == DiagnosticDescriptors.InvalidEventTypeNameId);
        Assert.Contains(declarationAnalyzer.SupportedDiagnostics, static diagnostic => diagnostic.Id == DiagnosticDescriptors.InvalidEventTypeNameId);
    }

    [Theory]
    [InlineData("ru", "Удалить атрибут [EventType]", "Использовать тип события 'Known'")]
    [InlineData("en", "Remove [EventType] attribute", "Use event type 'Known'")]
    [InlineData("de", "Remove [EventType] attribute", "Use event type 'Known'")]
    public void FixTitles_AreLocalizedWithEnglishFallback(
        string cultureName,
        string expectedRemoveTitle,
        string expectedReplaceTitle)
    {
        var originalCulture = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);

            Assert.Equal(expectedRemoveTitle, Localization.RemoveEventTypeAttributeTitle);
            Assert.Equal(expectedReplaceTitle, Localization.GetReplaceQueryEventTypeTitle("Known"));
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
        string equivalenceKey,
        ImmutableArray<Diagnostic> diagnostics)
    {
        var provider = new InvalidEventTypeNameCodeFixProvider();
        var fixAllContext = new FixAllContext(
            document,
            provider,
            scope,
            equivalenceKey,
            [DiagnosticDescriptors.InvalidEventTypeNameId],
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

        await new InvalidEventTypeNameCodeFixProvider().RegisterCodeFixesAsync(codeFixContext);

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
            .WithAnalyzers([new QueryEventTypesAnalyzer(), new EventTypeDeclarationAnalyzer()])
            .GetAnalyzerDiagnosticsAsync();

        return
        [
            .. diagnostics
                .Where(static diagnostic =>
                    diagnostic.Id is DiagnosticDescriptors.UnknownQueryEventTypeId or DiagnosticDescriptors.InvalidEventTypeNameId)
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
