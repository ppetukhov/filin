using System.Collections.Immutable;

using Filin.CodeFixes;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Filin.Generators.Tests;

public sealed class InvalidEventTypeNameCodeFixProviderGuardTests
{
    [Fact]
    public async Task RegisterCodeFixes_SpanOutsideExpression_RegistersNothing()
    {
        const string source = "public sealed class Known;";

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var root = await GetRootAsync(document);
        var span = root.DescendantTokens().First(static token => token.IsKind(SyntaxKind.ClassKeyword)).Span;
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.InvalidEventTypeNameId,
            span);

        var actions = await RegisterAsync(document, span, [diagnostic]);

        Assert.Empty(actions);
    }

    [Fact]
    public async Task RegisterCodeFixes_ExpressionOutsideAttribute_RegistersNothing()
    {
        const string source = """
            public sealed class Holder
            {
                public string Value => "Known";
            }
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var root = await GetRootAsync(document);
        var span = GetLiteralSpan(root, "Known");
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.InvalidEventTypeNameId,
            span);

        var actions = await RegisterAsync(document, span, [diagnostic]);

        Assert.Empty(actions);
    }

    [Fact]
    public async Task RegisterCodeFixes_AttributeOnProperty_RegistersNothing()
    {
        const string source = """
            using Filin;

            namespace Sample;

            public sealed class Container
            {
                [EventType("Known")]
                public string Name { get; }
            }
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var root = await GetRootAsync(document);
        var span = GetLiteralSpan(root, "Known");
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.InvalidEventTypeNameId,
            span);

        var actions = await RegisterAsync(document, span, [diagnostic]);

        Assert.Empty(actions);
    }

    [Fact]
    public async Task RegisterCodeFixes_UnresolvedAttributeConstructor_RegistersNothing()
    {
        const string source = """
            using System;

            namespace Sample;

            [Unknown("Known")]
            public sealed class Known;
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var root = await GetRootAsync(document);
        var span = GetLiteralSpan(root, "Known");
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.InvalidEventTypeNameId,
            span);

        var actions = await RegisterAsync(document, span, [diagnostic]);

        Assert.Empty(actions);
    }

    [Fact]
    public async Task RegisterCodeFixes_ForeignAttributes_RegisterNothing()
    {
        const string source = """
            using System;

            namespace Sample;

            public sealed class EventTypeAttribute : Attribute
            {
                public EventTypeAttribute(string eventType) { }
            }

            [EventType("Known")]
            public sealed class Known;
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var root = await GetRootAsync(document);
        var span = GetLiteralSpan(root, "Known");
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.InvalidEventTypeNameId,
            span);

        var actions = await RegisterAsync(document, span, [diagnostic]);

        Assert.Empty(actions);
    }

    [Fact]
    public async Task RegisterCodeFixes_NonConstantQueryEventValue_OffersOnlyRemove()
    {
        const string source = """
            using Filin;

            namespace Sample;

            public static class Names
            {
                public static readonly string Value = "Known";
            }

            [QueryEventTypes(Names.Value)]
            public sealed class Projector;
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var root = await GetRootAsync(document);
        var span = root.DescendantNodes()
            .OfType<MemberAccessExpressionSyntax>()
            .First(static expression => string.Equals(expression.ToString(), "Names.Value", StringComparison.Ordinal))
            .Span;
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.InvalidEventTypeNameId,
            span);

        var actions = await RegisterAsync(document, span, [diagnostic]);

        var action = Assert.Single(actions);
        Assert.Equal(QueryEventTypesCodeFixProvider.RemoveQueryEventTypeEquivalenceKey, action.EquivalenceKey);
    }

    [Fact]
    public async Task RegisterCodeFixes_NonConstantEventTypeName_OffersOnlyRemove()
    {
        const string source = """
            using Filin;

            namespace Sample;

            public static class Names
            {
                public static readonly string Value = "Known";
            }

            [EventType(Names.Value)]
            public sealed class Known;
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var root = await GetRootAsync(document);
        var span = root.DescendantNodes()
            .OfType<MemberAccessExpressionSyntax>()
            .First(static expression => string.Equals(expression.ToString(), "Names.Value", StringComparison.Ordinal))
            .Span;
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.InvalidEventTypeNameId,
            span);

        var actions = await RegisterAsync(document, span, [diagnostic]);

        var action = Assert.Single(actions);
        Assert.Equal(InvalidEventTypeNameCodeFixProvider.RemoveEventTypeAttributeEquivalenceKey, action.EquivalenceKey);
    }

    [Fact]
    public void TryMoveVersionToArgument_AttributeWithoutArgumentList_ReturnsFalse()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType]
            public sealed class Known;
            """;
        var (tree, _) = CodeFixTestHelper.CreateSyntaxModel(source);
        var root = tree.GetRoot(TestContext.Current.CancellationToken);
        var attribute = CodeFixTestHelper.FindAttribute(tree, "EventType");

        var result = InvalidEventTypeNameCodeFixProvider.TryMoveVersionToArgument(
            root,
            attribute.Name,
            "Known",
            1,
            out var newRoot);

        Assert.False(result);
        Assert.Null(newRoot);
    }

    [Fact]
    public void TryMoveVersionToArgument_TargetNotArgument_ReturnsFalse()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("Known@1")]
            public sealed class Known;
            """;
        var (tree, _) = CodeFixTestHelper.CreateSyntaxModel(source);
        var root = tree.GetRoot(TestContext.Current.CancellationToken);
        var attribute = CodeFixTestHelper.FindAttribute(tree, "EventType");

        var result = InvalidEventTypeNameCodeFixProvider.TryMoveVersionToArgument(
            root,
            attribute.Name,
            "Known",
            1,
            out var newRoot);

        Assert.False(result);
        Assert.Null(newRoot);
    }

    [Fact]
    public async Task RemoveQueryEventTypeAsync_TargetOutsideAttribute_ReturnsSameDocument()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("Known")]
            public sealed class Projector;

            public sealed class Holder
            {
                public string Value => "outside";
            }
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var tree = await GetSyntaxTreeAsync(document);
        var model = await GetModelAsync(document);
        var root = await GetRootAsync(document);
        var attribute = CodeFixTestHelper.FindAttribute(tree, "QueryEventTypes");
        var constructor = CodeFixTestHelper.GetAttributeConstructor(model, attribute);
        var target = root.DescendantNodes()
            .OfType<LiteralExpressionSyntax>()
            .Single(static node => node.Token.ValueText == "outside");

        var result = await InvalidEventTypeNameCodeFixProvider.RemoveQueryEventTypeAsync(
            document,
            target,
            constructor,
            TestContext.Current.CancellationToken);

        Assert.Same(document, result);
    }

    [Fact]
    public async Task RemoveAttributeAsync_TargetOutsideAttribute_ReturnsSameDocument()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("Known")]
            public sealed class Known;

            public sealed class Holder
            {
                public string Value => "outside";
            }
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var root = await GetRootAsync(document);
        var target = root.DescendantNodes()
            .OfType<LiteralExpressionSyntax>()
            .Single(static node => node.Token.ValueText == "outside");

        var result = await InvalidEventTypeNameCodeFixProvider.RemoveAttributeAsync(
            document,
            target,
            TestContext.Current.CancellationToken);

        Assert.Same(document, result);
    }

    [Fact]
    public async Task MoveEventTypeVersionAsync_TargetNotArgument_ReturnsSameDocument()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("Known@1")]
            public sealed class Known;
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var tree = await GetSyntaxTreeAsync(document);
        var attribute = CodeFixTestHelper.FindAttribute(tree, "EventType");

        var result = await InvalidEventTypeNameCodeFixProvider.MoveEventTypeVersionAsync(
            document,
            attribute.Name,
            "Known",
            1,
            TestContext.Current.CancellationToken);

        Assert.Same(document, result);
    }

    static async Task<List<CodeAction>> RegisterAsync(
        Document document,
        TextSpan span,
        ImmutableArray<Diagnostic> diagnostics)
    {
        var actions = new List<CodeAction>();
        var context = new CodeFixContext(
            document,
            span,
            diagnostics,
            (action, _) => actions.Add(action),
            TestContext.Current.CancellationToken);

        await new InvalidEventTypeNameCodeFixProvider().RegisterCodeFixesAsync(context);

        return actions;
    }

    static async Task<SyntaxTree> GetSyntaxTreeAsync(Document document) =>
        await document.GetSyntaxTreeAsync(TestContext.Current.CancellationToken)
        ?? throw new InvalidOperationException("Syntax tree was not created.");

    static async Task<SemanticModel> GetModelAsync(Document document) =>
        await document.GetSemanticModelAsync(TestContext.Current.CancellationToken)
        ?? throw new InvalidOperationException("Semantic model was not created.");

    static async Task<SyntaxNode> GetRootAsync(Document document) =>
        await document.GetSyntaxRootAsync(TestContext.Current.CancellationToken)
        ?? throw new InvalidOperationException("Syntax root was not created.");

    static TextSpan GetLiteralSpan(SyntaxNode root, string value) =>
        root.DescendantNodes()
            .OfType<LiteralExpressionSyntax>()
            .First(node => string.Equals(node.Token.ValueText, value, StringComparison.Ordinal))
            .Span;
}
