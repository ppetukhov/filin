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
    public async Task InvalidCharacterInQueryEventValue_OffersReplaceWithDeclaredNameAndRemove()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("Known\u200B")]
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
    public async Task ReplaceInvalidCharacterInQueryEventValue_UsesDeclaredCanonicalName()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("Known\u200B")]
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
    public async Task InvalidCharacterInQueryEventValue_WithoutDeclaredCandidate_OffersOnlyRemove()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("Unknown\u200B")]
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
    public async Task EventTypeWithFormatCharacter_OffersReplaceAndRemove()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("Known\u200B")]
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
    public async Task EventTypeWithFormatCharacter_ReplacesWithSanitizedName()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("Known\u200B")]
            public sealed class Known;
            """;

        var result = await ApplyFixAsync(
            source,
            QueryEventTypesCodeFixProvider.ReplaceQueryEventTypeEquivalenceKeyPrefix + "Known");

        Assert.Contains("[EventType(\"Known\")]", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task EventTypeWithInternalFormatCharacter_ReplacesWithSanitizedName()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("Known\u200BEvent")]
            public sealed class KnownEvent;
            """;

        var result = await ApplyFixAsync(
            source,
            QueryEventTypesCodeFixProvider.ReplaceQueryEventTypeEquivalenceKeyPrefix + "KnownEvent");

        Assert.Contains("[EventType(\"KnownEvent\")]", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task EventTypeWithInternalWhitespaceAndAtCharacters_ReportsNoDiagnostics()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("Known Event")]
            public sealed class FirstEvent;

            [EventType("Known@Name")]
            public sealed class SecondEvent;

            [EventType("Known@1", 0)]
            public sealed class ThirdEvent;
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);

        Assert.Empty(await GetDiagnosticsAsync(document));
    }

    [Fact]
    public async Task EventTypeWithLeadingAndTrailingWhitespace_OffersTrimmedReplacement()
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
        Assert.Contains(actions, static action => action.EquivalenceKey == QueryEventTypesCodeFixProvider.ReplaceQueryEventTypeEquivalenceKeyPrefix + "Known");
        Assert.Contains(actions, static action => action.EquivalenceKey == InvalidEventTypeNameCodeFixProvider.RemoveEventTypeAttributeEquivalenceKey);

        var result = await ApplyFixAsync(
            source,
            QueryEventTypesCodeFixProvider.ReplaceQueryEventTypeEquivalenceKeyPrefix + "Known");

        Assert.Contains("[EventType(\"Known\")]", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task QueryEventValueWithLeadingAndTrailingWhitespace_ReplacesWithTrimmedDeclaredName()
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
    public async Task InternalFormatCharacterInQueryEventValue_ReplacesWithDeclaredNameWithoutInvalidCharacters()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("Known\u200BEvent")]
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

            [EventType("Known\u200B")]
            public sealed class Known;

            [QueryEventTypes("Known\u200B")]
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
    [InlineData("ru", "Удалить атрибут [EventType]", "Использовать тип события 'Known'", "Перенести версию в аргумент [EventType]")]
    [InlineData("en", "Remove [EventType] attribute", "Use event type 'Known'", "Move version to the [EventType] argument")]
    [InlineData("de", "Remove [EventType] attribute", "Use event type 'Known'", "Move version to the [EventType] argument")]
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

            Assert.Equal(expectedRemoveTitle, Localization.RemoveEventTypeAttributeTitle);
            Assert.Equal(expectedReplaceTitle, Localization.GetReplaceQueryEventTypeTitle("Known"));
            Assert.Equal(expectedMoveTitle, Localization.MoveEventTypeVersionToArgumentTitle);
        }
        finally
        {
            CultureInfo.CurrentUICulture = originalCulture;
        }
    }

    [Fact]
    public async Task VersionSuffixWithoutVersion_OffersMoveVersionAndRemove()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("Known@1")]
            public sealed class Known;
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnostic = Assert.Single(await GetDiagnosticsAsync(document));
        var actions = await GetActionsAsync(document, diagnostic);

        Assert.Equal(2, actions.Count);
        Assert.Contains(actions, static action => action.EquivalenceKey == InvalidEventTypeNameCodeFixProvider.RemoveEventTypeAttributeEquivalenceKey);
        Assert.Contains(actions, static action => action.EquivalenceKey == InvalidEventTypeNameCodeFixProvider.MoveEventTypeVersionToArgumentEquivalenceKey);
    }

    [Fact]
    public async Task VersionSuffixWithoutVersion_MovesVersionToArgument()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("Known@1")]
            public sealed class Known;
            """;

        var result = await ApplyFixAsync(source, InvalidEventTypeNameCodeFixProvider.MoveEventTypeVersionToArgumentEquivalenceKey);

        Assert.Contains("[EventType(\"Known\", 1)]", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task VersionSuffixWithNamedEventType_MovesVersionToNamedArgument()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType(eventType: "Known@1")]
            public sealed class Known;
            """;

        var result = await ApplyFixAsync(source, InvalidEventTypeNameCodeFixProvider.MoveEventTypeVersionToArgumentEquivalenceKey);

        Assert.Contains("[EventType(eventType: \"Known\", version: 1)]", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Theory]
    [InlineData("Course Created@2", "\"Course Created\", 2")]
    [InlineData("Known@0", "\"Known\", 0")]
    [InlineData("Known@01", "\"Known\", 1")]
    [InlineData("Known@1@2", "\"Known@1\", 2")]
    [InlineData("Known@4294967295", "\"Known\", 4294967295u")]
    [InlineData(" Known@1 ", "\"Known\", 1")]
    public async Task VersionSuffixWithoutVersion_PreservesBaseNameAndFormatsVersion(string eventTypeName, string expectedArguments)
    {
        var source = $$"""
            using Filin;

            namespace Sample;

            [EventType("{{eventTypeName}}")]
            public sealed class Known;
            """;

        var result = await ApplyFixAsync(source, InvalidEventTypeNameCodeFixProvider.MoveEventTypeVersionToArgumentEquivalenceKey);

        Assert.Contains($"[EventType({expectedArguments})]", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task VersionSuffixWithInvalidCharacter_SanitizesAndMovesVersion()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("Known\u200B@1")]
            public sealed class Known;
            """;

        var result = await ApplyFixAsync(source, InvalidEventTypeNameCodeFixProvider.MoveEventTypeVersionToArgumentEquivalenceKey);

        Assert.Contains("[EventType(\"Known\", 1)]", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task VersionSuffixWithVersionArgument_ReportsNoDiagnostics()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("Known@1", 0)]
            public sealed class Known;

            [EventType(eventType: "Other@2", version: 0)]
            public sealed class Other;
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);

        Assert.Empty(await GetDiagnosticsAsync(document));
    }

    [Theory]
    [InlineData("@1")]
    [InlineData("Known@99999999999999999999")]
    public async Task VersionSuffixThatCannotBeMoved_OffersOnlyRemove(string eventTypeName)
    {
        var source = $$"""
            using Filin;

            namespace Sample;

            [EventType("{{eventTypeName}}")]
            public sealed class Known;
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnostic = Assert.Single(await GetDiagnosticsAsync(document));
        var actions = await GetActionsAsync(document, diagnostic);

        var action = Assert.Single(actions);
        Assert.Equal(InvalidEventTypeNameCodeFixProvider.RemoveEventTypeAttributeEquivalenceKey, action.EquivalenceKey);
    }

    [Fact]
    public async Task FixAll_MovesVersionSuffixesToArguments()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("First@1")]
            public sealed class FirstEvent;

            [EventType("Second Name@2")]
            public sealed class SecondEvent;
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnostics = await GetDiagnosticsAsync(document);

        Assert.Equal(2, diagnostics.Length);

        var changedDocument = await ApplyFixAllAsync(
            document,
            FixAllScope.Document,
            InvalidEventTypeNameCodeFixProvider.MoveEventTypeVersionToArgumentEquivalenceKey,
            diagnostics);
        var text = NormalizeNewLines((await changedDocument.GetTextAsync(TestContext.Current.CancellationToken)).ToString());

        Assert.Contains("[EventType(\"First\", 1)]", text, StringComparison.Ordinal);
        Assert.Contains("[EventType(\"Second Name\", 2)]", text, StringComparison.Ordinal);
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
