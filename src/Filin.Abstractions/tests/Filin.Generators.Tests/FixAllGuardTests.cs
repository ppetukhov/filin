using System.Collections.Immutable;

using Filin.CodeFixes;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Filin.Generators.Tests;

public sealed class FixAllGuardTests
{
    const string InvalidTagsSource = """
        using Filin;

        namespace Sample;

        [EventTag("course:")]
        public sealed class Course;

        [QueryTags("course:")]
        public sealed class TagProjector;

        [QueryTagParameters(1, "course", "student:", From = "new-student:")]
        public sealed class ParameterProjector;
        """;

    [Fact]
    public async Task QueryEventTypesFixAllProvider_NullContext_Throws()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(
            () => QueryEventTypesFixAllProvider.Instance.GetFixAsync(null!));
    }

    [Fact]
    public async Task QueryEventTypesFixAllProvider_UnresolvedAttribute_ReturnsNull()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [Unknown("missing")]
            public sealed class Projector;
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var root = await GetRootAsync(document);
        var span = GetLiteralSpan(root, "missing");
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.UnknownQueryEventTypeId,
            span);
        var provider = new QueryEventTypesCodeFixProvider();

        var result = await GetFixAllActionAsync(
            document,
            provider,
            FixAllScope.Document,
            QueryEventTypesCodeFixProvider.RemoveQueryEventTypeEquivalenceKey,
            [DiagnosticDescriptors.UnknownQueryEventTypeId],
            [diagnostic]);

        Assert.Null(result);
    }

    [Fact]
    public async Task InvalidTagNameFixAllProvider_NullContext_Throws()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(
            () => InvalidTagNameFixAllProvider.Instance.GetFixAsync(null!));
    }

    [Fact]
    public async Task InvalidTagNameFixAllProvider_UnsupportedOrNoOp_ReturnsNull()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventTag("course:")]
            public sealed class Course;

            public sealed class Holder
            {
                public string Value => "outside";
            }
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var provider = new InvalidTagNameCodeFixProvider();
        var root = await GetRootAsync(document);
        var span = GetLiteralSpan(root, "outside");
        var invalidTargetDiagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.InvalidTagNameId,
            span);

        Assert.Null(await GetFixAllActionAsync(
            document,
            provider,
            FixAllScope.Document,
            "Unsupported",
            [DiagnosticDescriptors.InvalidTagNameId],
            []));
        Assert.Null(await GetFixAllActionAsync(
            document,
            provider,
            FixAllScope.Document,
            InvalidTagNameCodeFixProvider.ReplaceInvalidTagEquivalenceKey,
            [DiagnosticDescriptors.UnmatchedQueryTagId],
            []));
        Assert.Null(await GetFixAllActionAsync(
            document,
            provider,
            FixAllScope.Document,
            InvalidTagNameCodeFixProvider.ReplaceInvalidTagEquivalenceKey,
            [DiagnosticDescriptors.InvalidTagNameId],
            []));
        Assert.Null(await GetFixAllActionAsync(
            document,
            provider,
            FixAllScope.Document,
            InvalidTagNameCodeFixProvider.ReplaceInvalidTagEquivalenceKey,
            [DiagnosticDescriptors.InvalidTagNameId],
            [invalidTargetDiagnostic]));
    }

    [Theory]
    [InlineData(InvalidTagNameCodeFixProvider.RemoveInvalidEventTagEquivalenceKey, "[EventTag", "[QueryTags")]
    [InlineData(InvalidTagNameCodeFixProvider.RemoveInvalidQueryTagEquivalenceKey, "[QueryTags", "[EventTag")]
    [InlineData(InvalidTagNameCodeFixProvider.RemoveInvalidQueryTagParameterEquivalenceKey, "\"student:\"", "new-student:")]
    [InlineData(InvalidTagNameCodeFixProvider.RemoveInvalidTagFromEquivalenceKey, "new-student:", "\"student:\"")]
    public async Task InvalidTagNameFixAllProvider_RemoveEquivalenceKeys_RemoveMatchingKind(
        string equivalenceKey,
        string removedMarker,
        string retainedMarker)
    {
        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, InvalidTagsSource);

        var result = await QueryTagTestHelper.ApplyFixAllAsync(
            document,
            new InvalidTagNameAnalyzer(),
            DiagnosticDescriptors.InvalidTagNameId,
            new InvalidTagNameCodeFixProvider(),
            FixAllScope.Document,
            equivalenceKey);
        var text = QueryTagTestHelper.NormalizeNewLines(result.Text);

        Assert.DoesNotContain(removedMarker, text, StringComparison.Ordinal);
        Assert.Contains(retainedMarker, text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task MissingQueryEventTypesFixAllProvider_NullContext_Throws()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(
            () => MissingQueryEventTypesFixAllProvider.Instance.GetFixAsync(null!));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Unsupported")]
    [InlineData("ChangeQueryId:not-a-number")]
    public async Task MissingQueryEventTypesFixAllProvider_InvalidEquivalenceKey_ReturnsNull(string? equivalenceKey)
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryTags(1, "course")]
            public sealed class Projector;
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var provider = new MissingQueryEventTypesCodeFixProvider();

        var result = await GetFixAllActionAsync(
            document,
            provider,
            FixAllScope.Document,
            equivalenceKey,
            [DiagnosticDescriptors.MissingQueryEventTypesId],
            []);

        Assert.Null(result);
    }

    [Fact]
    public async Task MissingQueryEventTypesFixAllProvider_NoDiagnosticsOrInvalidTarget_ReturnsNull()
    {
        const string source = """
            using Filin;

            namespace Sample;

            public sealed class Host
            {
                [QueryTags("course")]
                public void Handle() { }
            }
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var provider = new MissingQueryEventTypesCodeFixProvider();
        var root = await GetRootAsync(document);
        var span = GetLiteralSpan(root, "course");
        var invalidTargetDiagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.MissingQueryEventTypesId,
            span);

        Assert.Null(await GetFixAllActionAsync(
            document,
            provider,
            FixAllScope.Document,
            MissingQueryEventTypesCodeFixProvider.AddQueryEventTypesEquivalenceKey,
            [DiagnosticDescriptors.MissingQueryEventTypesId],
            []));
        Assert.Null(await GetFixAllActionAsync(
            document,
            provider,
            FixAllScope.Document,
            MissingQueryEventTypesCodeFixProvider.AddQueryEventTypesEquivalenceKey,
            [DiagnosticDescriptors.MissingQueryEventTypesId],
            [invalidTargetDiagnostic]));
    }

    [Theory]
    [InlineData(FixAllScope.Document)]
    [InlineData(FixAllScope.Project)]
    [InlineData(FixAllScope.Solution)]
    public async Task MissingQueryEventTypesFixAllProvider_AddQueryEventTypes_WorksAcrossScopes(FixAllScope scope)
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryTags(1, "course")]
            public sealed class Projector;
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);

        var result = await QueryTagTestHelper.ApplyFixAllAsync(
            document,
            new MissingQueryEventTypesAnalyzer(),
            DiagnosticDescriptors.MissingQueryEventTypesId,
            new MissingQueryEventTypesCodeFixProvider(),
            scope,
            MissingQueryEventTypesCodeFixProvider.AddQueryEventTypesEquivalenceKey);

        Assert.Contains("[QueryEventTypes(1)]", QueryTagTestHelper.NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task UnmatchedQueryTagFixAllProviders_NullContext_Throws()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(
            () => UnmatchedQueryTagFixAllProvider.QueryTags.GetFixAsync(null!));
        await Assert.ThrowsAsync<ArgumentNullException>(
            () => UnmatchedQueryTagFixAllProvider.QueryTagParameters.GetFixAsync(null!));
    }

    [Fact]
    public async Task UnmatchedQueryTagFixAllProviders_GuardAndNoOp_ReturnNull()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryTags("bad")]
            [QueryTagParameters("bad")]
            public sealed class Projector;

            public sealed class Holder
            {
                public string Value => "outside";
            }
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var root = await GetRootAsync(document);
        var span = GetLiteralSpan(root, "outside");
        var queryTagsDiagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.UnmatchedQueryTagId,
            span);
        var queryTagParametersDiagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.UnmatchedQueryTagParameterId,
            span);
        var queryTagsProvider = new QueryTagsCodeFixProvider();
        var queryTagParametersProvider = new QueryTagParametersCodeFixProvider();

        Assert.Null(await GetFixAllActionAsync(
            document,
            queryTagsProvider,
            FixAllScope.Document,
            "Unsupported",
            [DiagnosticDescriptors.UnmatchedQueryTagId],
            []));
        Assert.Null(await GetFixAllActionAsync(
            document,
            queryTagsProvider,
            FixAllScope.Document,
            QueryTagsCodeFixProvider.RemoveQueryTagEquivalenceKey,
            [DiagnosticDescriptors.UnmatchedQueryTagParameterId],
            []));
        Assert.Null(await GetFixAllActionAsync(
            document,
            queryTagsProvider,
            FixAllScope.Document,
            QueryTagsCodeFixProvider.RemoveQueryTagEquivalenceKey,
            [DiagnosticDescriptors.UnmatchedQueryTagId],
            []));
        Assert.Null(await GetFixAllActionAsync(
            document,
            queryTagsProvider,
            FixAllScope.Document,
            QueryTagsCodeFixProvider.RemoveQueryTagEquivalenceKey,
            [DiagnosticDescriptors.UnmatchedQueryTagId],
            [queryTagsDiagnostic]));
        Assert.Null(await GetFixAllActionAsync(
            document,
            queryTagParametersProvider,
            FixAllScope.Document,
            "Unsupported",
            [DiagnosticDescriptors.UnmatchedQueryTagParameterId],
            []));
        Assert.Null(await GetFixAllActionAsync(
            document,
            queryTagParametersProvider,
            FixAllScope.Document,
            QueryTagParametersCodeFixProvider.RemoveQueryTagParameterEquivalenceKey,
            [DiagnosticDescriptors.UnmatchedQueryTagParameterId],
            [queryTagParametersDiagnostic]));
    }

    [Theory]
    [InlineData(FixAllScope.Document)]
    [InlineData(FixAllScope.Project)]
    [InlineData(FixAllScope.Solution)]
    public async Task QueryTagsFixAllProvider_RemovesUnmatchedTagAcrossScopes(FixAllScope scope)
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(1, "CourseRenamed")]
            [QueryTags(1, "missing")]
            public sealed class Projector;

            [EventType("CourseRenamed")]
            public sealed class CourseRenamed([EventTag("course")] System.Guid CourseId);
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);

        var result = await QueryTagTestHelper.ApplyFixAllAsync(
            document,
            new QueryTagsAnalyzer(),
            DiagnosticDescriptors.UnmatchedQueryTagId,
            new QueryTagsCodeFixProvider(),
            scope,
            QueryTagsCodeFixProvider.RemoveQueryTagEquivalenceKey);

        Assert.DoesNotContain("[QueryTags", result.Text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Theory]
    [InlineData(FixAllScope.Document)]
    [InlineData(FixAllScope.Project)]
    [InlineData(FixAllScope.Solution)]
    public async Task QueryTagParametersFixAllProvider_RemovesUnmatchedParameterAcrossScopes(FixAllScope scope)
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(1, "CourseRenamed")]
            [QueryTagParameters(1, "missing")]
            public sealed class Projector;

            [EventType("CourseRenamed")]
            public sealed class CourseRenamed([EventTag("course")] System.Guid CourseId);
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);

        var result = await QueryTagTestHelper.ApplyFixAllAsync(
            document,
            new QueryTagParametersAnalyzer(),
            DiagnosticDescriptors.UnmatchedQueryTagParameterId,
            new QueryTagParametersCodeFixProvider(),
            scope,
            QueryTagParametersCodeFixProvider.RemoveQueryTagParameterEquivalenceKey);

        Assert.DoesNotContain("[QueryTagParameters", result.Text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    static async Task<CodeAction?> GetFixAllActionAsync(
        Document document,
        CodeFixProvider provider,
        FixAllScope scope,
        string? equivalenceKey,
        IEnumerable<string> diagnosticIds,
        ImmutableArray<Diagnostic> diagnostics)
    {
        var context = new FixAllContext(
            document,
            provider,
            scope,
            equivalenceKey,
            diagnosticIds,
            new DocumentDiagnosticProvider(diagnostics),
            TestContext.Current.CancellationToken);

        var fixAllProvider = provider.GetFixAllProvider()
            ?? throw new InvalidOperationException("Fix-all provider is not configured.");

        return await fixAllProvider.GetFixAsync(context);
    }

    static async Task<SyntaxNode> GetRootAsync(Document document) =>
        await document.GetSyntaxRootAsync(TestContext.Current.CancellationToken)
        ?? throw new InvalidOperationException("Syntax root was not created.");

    static TextSpan GetLiteralSpan(SyntaxNode root, string value) =>
        root.DescendantNodes()
            .OfType<LiteralExpressionSyntax>()
            .First(node => string.Equals(node.Token.ValueText, value, StringComparison.Ordinal))
            .Span;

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
