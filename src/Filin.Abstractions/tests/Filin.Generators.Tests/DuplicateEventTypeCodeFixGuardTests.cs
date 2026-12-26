using System.Collections.Immutable;
using System.Reflection;

using Filin.CodeFixes;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Filin.Generators.Tests;

public sealed class DuplicateEventTypeCodeFixGuardTests
{
    [Fact]
    public async Task RegisterCodeFixes_SpanOutsideAttribute_DoesNothing()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("SameEvent")]
            public sealed class FirstEvent;
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var root = await GetRootAsync(document);
        var declaration = root.DescendantNodes().OfType<ClassDeclarationSyntax>().Single();
        var diagnostic = await CreateDiagnosticAsync(document, declaration.Identifier.Span);
        var actions = await GetActionsAsync(document, diagnostic);

        Assert.Empty(actions);
    }

    [Fact]
    public async Task RegisterCodeFixes_ForeignAttribute_DoesNothing()
    {
        const string source = """
            using System;

            namespace Sample;

            [Obsolete("SameEvent")]
            public sealed class Plain;
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var tree = await document.GetSyntaxTreeAsync(TestContext.Current.CancellationToken)
            ?? throw new InvalidOperationException("Syntax tree was not created.");
        var attribute = CodeFixTestHelper.FindAttribute(tree, "Obsolete");
        var diagnostic = await CreateDiagnosticAsync(document, attribute.ArgumentList!.Arguments[0].Expression.Span);
        var actions = await GetActionsAsync(document, diagnostic);

        Assert.Empty(actions);
    }

    [Fact]
    public async Task RegisterCodeFixes_InvalidEventTypeName_DoesNothing()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType(" bad ")]
            public sealed class FirstEvent;
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var tree = await document.GetSyntaxTreeAsync(TestContext.Current.CancellationToken)
            ?? throw new InvalidOperationException("Syntax tree was not created.");
        var attribute = CodeFixTestHelper.FindAttribute(tree, "EventType");
        var diagnostic = await CreateDiagnosticAsync(document, attribute.ArgumentList!.Arguments[0].Expression.Span);
        var actions = await GetActionsAsync(document, diagnostic);

        Assert.Empty(actions);
    }

    [Fact]
    public void TryApplyVersion_WhenAttributeHasNoArgumentList_ReturnsFalse()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("SameEvent")]
            public sealed class FirstEvent;
            """;

        var (tree, model) = CodeFixTestHelper.CreateSyntaxModel(source);
        var attribute = CodeFixTestHelper.FindAttribute(tree, "EventType");
        var constructor = CodeFixTestHelper.GetAttributeConstructor(model, attribute);
        var attributeWithoutArguments = attribute.WithArgumentList(null);

        var applied = DuplicateEventTypeCodeFixProvider.TryApplyVersion(
            tree.GetRoot(TestContext.Current.CancellationToken),
            attributeWithoutArguments,
            constructor,
            1,
            out var newRoot);

        Assert.False(applied);
        Assert.Null(newRoot);
    }

    [Fact]
    public async Task IncreaseVersionAsync_WhenSpanIsOutsideAttribute_ReturnsSameDocument()
    {
        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, """
            using Filin;

            namespace Sample;

            [EventType("SameEvent")]
            public sealed class FirstEvent;
            """);
        var root = await GetRootAsync(document);
        var method = typeof(DuplicateEventTypeCodeFixProvider).GetMethod(
            "IncreaseVersionAsync",
            BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException("IncreaseVersionAsync was not found.");
        var task = method.Invoke(
            null,
            [document, root.GetFirstToken().Span, 1u, TestContext.Current.CancellationToken]) as Task<Document>
            ?? throw new InvalidOperationException("IncreaseVersionAsync did not return a task.");

        var result = await task;

        Assert.Same(document, result);
    }

    [Fact]
    public void FixAllProvider_GetSupportedFixAllScopes_ReturnsExpectedScopes()
    {
        var scopes = DuplicateEventTypeFixAllProvider.Instance.GetSupportedFixAllScopes().ToArray();

        Assert.Equal([FixAllScope.Document, FixAllScope.Project, FixAllScope.Solution], scopes);
    }

    [Fact]
    public async Task FixAllProvider_GetFixAsync_NullContext_ThrowsArgumentNullException()
    {
        _ = await Assert.ThrowsAsync<ArgumentNullException>(() =>
            DuplicateEventTypeFixAllProvider.Instance.GetFixAsync(null!));
    }

    [Fact]
    public async Task FixAllProvider_GetFixAsync_WrongEquivalenceKey_ReturnsNull()
    {
        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, """
            using Filin;

            namespace Sample;

            [EventType("SameEvent")]
            public sealed class FirstEvent;
            """);
        var context = CreateFixAllContext(
            document,
            "WrongEquivalenceKey",
            ImmutableArray<Diagnostic>.Empty);

        var action = await DuplicateEventTypeFixAllProvider.Instance.GetFixAsync(context);

        Assert.Null(action);
    }

    [Fact]
    public async Task FixAllProvider_GetFixAsync_NoDiagnostics_ReturnsNull()
    {
        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, """
            using Filin;

            namespace Sample;

            [EventType("SameEvent")]
            public sealed class FirstEvent;
            """);
        var context = CreateFixAllContext(
            document,
            DuplicateEventTypeCodeFixProvider.IncreaseEventTypeVersionEquivalenceKey,
            ImmutableArray<Diagnostic>.Empty);

        var action = await DuplicateEventTypeFixAllProvider.Instance.GetFixAsync(context);

        Assert.Null(action);
    }

    static FixAllContext CreateFixAllContext(
        Document document,
        string equivalenceKey,
        ImmutableArray<Diagnostic> diagnostics) =>
        new(
            document,
            new DuplicateEventTypeCodeFixProvider(),
            FixAllScope.Document,
            equivalenceKey,
            [DiagnosticDescriptors.DuplicateEventTypeId],
            new DocumentDiagnosticProvider(diagnostics),
            TestContext.Current.CancellationToken);

    static async Task<Diagnostic> CreateDiagnosticAsync(Document document, TextSpan span) =>
        await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.DuplicateEventTypeId,
            span);

    static async Task<List<CodeAction>> GetActionsAsync(Document document, Diagnostic diagnostic) =>
        await GetActionsAsync(document, [diagnostic]);

    static async Task<List<CodeAction>> GetActionsAsync(Document document, ImmutableArray<Diagnostic> diagnostics)
    {
        var actions = new List<CodeAction>();
        var span = diagnostics.IsDefaultOrEmpty ? default : diagnostics[0].Location.SourceSpan;
        var codeFixContext = new CodeFixContext(
            document,
            span,
            diagnostics,
            (action, _) => actions.Add(action),
            TestContext.Current.CancellationToken);

        await new DuplicateEventTypeCodeFixProvider().RegisterCodeFixesAsync(codeFixContext);

        return actions;
    }

    static async Task<SyntaxNode> GetRootAsync(Document document) =>
        await document.GetSyntaxRootAsync(TestContext.Current.CancellationToken)
        ?? throw new InvalidOperationException("Syntax root was not created.");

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
