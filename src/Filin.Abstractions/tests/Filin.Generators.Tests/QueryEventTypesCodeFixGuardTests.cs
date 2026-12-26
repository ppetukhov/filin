using System.Collections.Immutable;

using Filin.CodeFixes;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Filin.Generators.Tests;

public sealed class QueryEventTypesCodeFixGuardTests
{
    [Fact]
    public async Task RegisterCodeFixes_SpanOutsideExpression_RegistersNothing()
    {
        const string source = "public sealed class Projector;";

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var root = await GetRootAsync(document);
        var span = root.DescendantTokens().First(static token => token.IsKind(SyntaxKind.ClassKeyword)).Span;
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.UnknownQueryEventTypeId,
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
                public string Value => "Missing";
            }
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var root = await GetRootAsync(document);
        var span = GetLiteralSpan(root, "Missing");
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.UnknownQueryEventTypeId,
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
                [QueryEventTypes("Missing")]
                public string Name { get; }
            }
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var root = await GetRootAsync(document);
        var span = GetLiteralSpan(root, "Missing");
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.UnknownQueryEventTypeId,
            span);

        var actions = await RegisterAsync(document, span, [diagnostic]);

        Assert.Empty(actions);
    }

    [Fact]
    public async Task RegisterCodeFixes_ForeignQueryEventTypesAttribute_RegistersNothing()
    {
        const string source = """
            using System;

            namespace Sample;

            public sealed class QueryEventTypesAttribute : Attribute
            {
                public QueryEventTypesAttribute(params string[] eventTypes) { }
            }

            [QueryEventTypes("Missing")]
            public sealed class Projector;
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var root = await GetRootAsync(document);
        var span = GetLiteralSpan(root, "Missing");
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.UnknownQueryEventTypeId,
            span);

        var actions = await RegisterAsync(document, span, [diagnostic]);

        Assert.Empty(actions);
    }

    [Fact]
    public async Task RegisterCodeFixes_NonConstantValue_OffersOnlyRemove()
    {
        const string source = """
            using Filin;

            namespace Sample;

            public static class Names
            {
                public static readonly string Missing = "Missing";
            }

            [QueryEventTypes(Names.Missing)]
            public sealed class Projector;
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var root = await GetRootAsync(document);
        var span = root.DescendantNodes()
            .OfType<MemberAccessExpressionSyntax>()
            .First(static expression => string.Equals(expression.ToString(), "Names.Missing", StringComparison.Ordinal))
            .Span;
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.UnknownQueryEventTypeId,
            span);

        var actions = await RegisterAsync(document, span, [diagnostic]);

        var action = Assert.Single(actions);
        Assert.Equal(QueryEventTypesCodeFixProvider.RemoveQueryEventTypeEquivalenceKey, action.EquivalenceKey);
    }

    [Fact]
    public async Task RegisterCodeFixes_NonStringValue_OffersOnlyRemove()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(1, "Known")]
            public sealed class Projector;

            [EventType("Known")]
            public sealed class Known;
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var root = await GetRootAsync(document);
        var span = root.DescendantNodes()
            .OfType<LiteralExpressionSyntax>()
            .First(static node => node.Token.ValueText == "1")
            .Span;
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.UnknownQueryEventTypeId,
            span);

        var actions = await RegisterAsync(document, span, [diagnostic]);

        var action = Assert.Single(actions);
        Assert.Equal(QueryEventTypesCodeFixProvider.RemoveQueryEventTypeEquivalenceKey, action.EquivalenceKey);
    }

    [Fact]
    public async Task RegisterCodeFixes_EmptyEventTypeName_OffersOnlyRemove()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("")]
            public sealed class Projector;

            [EventType("Known")]
            public sealed class Known;
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var root = await GetRootAsync(document);
        var span = GetLiteralSpan(root, string.Empty);
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.UnknownQueryEventTypeId,
            span);

        var actions = await RegisterAsync(document, span, [diagnostic]);

        var action = Assert.Single(actions);
        Assert.Equal(QueryEventTypesCodeFixProvider.RemoveQueryEventTypeEquivalenceKey, action.EquivalenceKey);
    }

    [Fact]
    public void FindTargetExpression_TokenSpanFallback_ReturnsEnclosingExpression()
    {
        var (tree, _) = CodeFixTestHelper.CreateSyntaxModel("""
            public sealed class Projector
            {
                public void Handle()
                {
                    "hello".Length;
                }
            }
            """);
        var root = tree.GetRoot(TestContext.Current.CancellationToken);
        var text = root.ToFullString();
        var start = text.IndexOf("\"hello\"", StringComparison.Ordinal);
        var end = text.IndexOf(';', start) + 1;

        var target = QueryEventTypesCodeFixProvider.FindTargetExpression(
            root,
            TextSpan.FromBounds(start, end));

        Assert.IsType<LiteralExpressionSyntax>(target);
    }

    [Fact]
    public void TryRemoveEventTypeFromRoot_TargetOutsideAttribute_ReturnsFalse()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("Missing")]
            public sealed class Projector;

            public sealed class Holder
            {
                public string Value => "Outside";
            }
            """;
        var (tree, model) = CodeFixTestHelper.CreateSyntaxModel(source);
        var root = tree.GetRoot(TestContext.Current.CancellationToken);
        var attribute = CodeFixTestHelper.FindAttribute(tree, "QueryEventTypes");
        var constructor = CodeFixTestHelper.GetAttributeConstructor(model, attribute);
        var target = root.DescendantNodes()
            .OfType<LiteralExpressionSyntax>()
            .First(static node => node.Token.ValueText == "Outside");

        var result = QueryEventTypesCodeFixProvider.TryRemoveEventTypeFromRoot(root, target, constructor, out var newRoot);

        Assert.False(result);
        Assert.Null(newRoot);
    }

    [Fact]
    public void TryRemoveEventTypeFromRoot_AttributeWithoutArgumentList_ReturnsFalse()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes]
            public sealed class Projector;
            """;
        var (tree, model) = CodeFixTestHelper.CreateSyntaxModel(source);
        var root = tree.GetRoot(TestContext.Current.CancellationToken);
        var attribute = CodeFixTestHelper.FindAttribute(tree, "QueryEventTypes");
        var constructor = CodeFixTestHelper.GetAttributeConstructor(model, attribute);

        var result = QueryEventTypesCodeFixProvider.TryRemoveEventTypeFromRoot(
            root,
            attribute.Name,
            constructor,
            out var newRoot);

        Assert.False(result);
        Assert.Null(newRoot);
    }

    [Fact]
    public void TryRemoveEventTypeFromRoot_TargetIsAttributeName_ReturnsFalse()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("Missing")]
            public sealed class Projector;
            """;
        var (tree, model) = CodeFixTestHelper.CreateSyntaxModel(source);
        var root = tree.GetRoot(TestContext.Current.CancellationToken);
        var attribute = CodeFixTestHelper.FindAttribute(tree, "QueryEventTypes");
        var constructor = CodeFixTestHelper.GetAttributeConstructor(model, attribute);

        var result = QueryEventTypesCodeFixProvider.TryRemoveEventTypeFromRoot(
            root,
            attribute.Name,
            constructor,
            out var newRoot);

        Assert.False(result);
        Assert.Null(newRoot);
    }

    [Fact]
    public void TryRemoveEventTypeFromRoot_NonArrayArgumentTarget_ReturnsFalse()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("Miss" + "ing")]
            public sealed class Projector;
            """;
        var (tree, model) = CodeFixTestHelper.CreateSyntaxModel(source);
        var root = tree.GetRoot(TestContext.Current.CancellationToken);
        var attribute = CodeFixTestHelper.FindAttribute(tree, "QueryEventTypes");
        var constructor = CodeFixTestHelper.GetAttributeConstructor(model, attribute);
        var target = attribute.DescendantNodes().OfType<LiteralExpressionSyntax>().First();

        var result = QueryEventTypesCodeFixProvider.TryRemoveEventTypeFromRoot(root, target, constructor, out var newRoot);

        Assert.False(result);
        Assert.Null(newRoot);
    }

    [Fact]
    public void TryRemoveEventTypeFromRoot_ArrayInitializerWithoutTarget_ReturnsFalse()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(new[] { "Known" })]
            public sealed class Projector;

            [EventType("Known")]
            public sealed class Known;
            """;
        var (tree, model) = CodeFixTestHelper.CreateSyntaxModel(source);
        var root = tree.GetRoot(TestContext.Current.CancellationToken);
        var attribute = CodeFixTestHelper.FindAttribute(tree, "QueryEventTypes");
        var constructor = CodeFixTestHelper.GetAttributeConstructor(model, attribute);

        var result = QueryEventTypesCodeFixProvider.TryRemoveEventTypeFromRoot(
            root,
            attribute.Name,
            constructor,
            out var newRoot);

        Assert.False(result);
        Assert.Null(newRoot);
    }

    [Fact]
    public void TryRemoveEventTypeFromRoot_ArrayWithoutInitializer_ReturnsFalse()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("Known")]
            public sealed class ValidProjector;

            [QueryEventTypes(new string[1])]
            public sealed class InvalidProjector;

            [EventType("Known")]
            public sealed class Known;
            """;
        var (tree, model) = CodeFixTestHelper.CreateSyntaxModel(source);
        var root = tree.GetRoot(TestContext.Current.CancellationToken);
        var validAttribute = CodeFixTestHelper.FindAttribute(tree, "QueryEventTypes", 0);
        var invalidAttribute = CodeFixTestHelper.FindAttribute(tree, "QueryEventTypes", 1);
        var constructor = CodeFixTestHelper.GetAttributeConstructor(model, validAttribute);

        var result = QueryEventTypesCodeFixProvider.TryRemoveEventTypeFromRoot(
            root,
            invalidAttribute.Name,
            constructor,
            out var newRoot);

        Assert.False(result);
        Assert.Null(newRoot);
    }

    [Fact]
    public void TryRemoveAttributeFromRoot_DetachedAttribute_ReturnsFalse()
    {
        var root = SyntaxFactory.ParseSyntaxTree(
            "public sealed class Projector;",
            cancellationToken: TestContext.Current.CancellationToken).GetRoot(TestContext.Current.CancellationToken);
        var detachedAttribute = SyntaxFactory.Attribute(SyntaxFactory.IdentifierName("QueryEventTypes"));

        var result = QueryEventTypesCodeFixProvider.TryRemoveAttributeFromRoot(root, detachedAttribute, out var newRoot);

        Assert.False(result);
        Assert.Null(newRoot);
    }

    [Fact]
    public void TryRemoveAttributeFromRoot_AttributeOnMethod_ReturnsFalse()
    {
        const string source = """
            public sealed class Container
            {
                [System.Obsolete]
                public void Handle() { }
            }
            """;
        var (tree, _) = CodeFixTestHelper.CreateSyntaxModel(source);
        var root = tree.GetRoot(TestContext.Current.CancellationToken);
        var attribute = CodeFixTestHelper.FindAttribute(tree, "Obsolete");

        var result = QueryEventTypesCodeFixProvider.TryRemoveAttributeFromRoot(root, attribute, out var newRoot);

        Assert.False(result);
        Assert.Null(newRoot);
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

        await new QueryEventTypesCodeFixProvider().RegisterCodeFixesAsync(context);

        return actions;
    }

    static async Task<SyntaxNode> GetRootAsync(Document document) =>
        await document.GetSyntaxRootAsync(TestContext.Current.CancellationToken)
        ?? throw new InvalidOperationException("Syntax root was not created.");

    static TextSpan GetLiteralSpan(SyntaxNode root, string value) =>
        root.DescendantNodes()
            .OfType<LiteralExpressionSyntax>()
            .First(node => string.Equals(node.Token.ValueText, value, StringComparison.Ordinal))
            .Span;
}

public sealed class QueryEventTypesCodeFixHelperGuardTests
{
    [Fact]
    public void GetAttributeName_WithoutFilinReference_ReturnsGlobalName()
    {
        var model = CreateModelWithoutFilin("namespace Sample;\npublic sealed class Projector;");

        var name = QueryEventTypesCodeFixHelper.GetAttributeName(model, 0);

        Assert.Equal("global::Filin.QueryEventTypes", name);
    }

    [Fact]
    public void GetAttributeName_WithUsingFilin_ReturnsSimpleName()
    {
        const string source = """
            using Filin;

            namespace Sample;

            public sealed class Projector;
            """;
        var (tree, model) = CodeFixTestHelper.CreateSyntaxModel(source);
        var position = tree.GetRoot(TestContext.Current.CancellationToken).DescendantNodes().OfType<ClassDeclarationSyntax>().Single().SpanStart;

        var name = QueryEventTypesCodeFixHelper.GetAttributeName(model, position);

        Assert.Equal("QueryEventTypes", name);
    }

    [Fact]
    public void GetAttributeName_WithoutUsing_ReturnsFilinQualifiedName()
    {
        const string source = """
            namespace Sample;

            public sealed class Projector;
            """;
        var (tree, model) = CodeFixTestHelper.CreateSyntaxModel(source);
        var position = tree.GetRoot(TestContext.Current.CancellationToken).DescendantNodes().OfType<ClassDeclarationSyntax>().Single().SpanStart;

        var name = QueryEventTypesCodeFixHelper.GetAttributeName(model, position);

        Assert.Equal("Filin.QueryEventTypes", name);
    }

    [Fact]
    public void GetAttributeName_WhenQualifiedNameIsShadowed_ReturnsGlobalName()
    {
        const string source = """
            namespace Sample;

            public sealed class QueryEventTypesAttribute : System.Attribute;

            public static class Filin
            {
                public sealed class QueryEventTypesAttribute : System.Attribute;
            }

            public sealed class Projector;
            """;
        var (tree, model) = CodeFixTestHelper.CreateSyntaxModel(source);
        var position = tree.GetRoot(TestContext.Current.CancellationToken).DescendantNodes().OfType<ClassDeclarationSyntax>().Last().SpanStart;

        var name = QueryEventTypesCodeFixHelper.GetAttributeName(model, position);

        Assert.Equal("global::Filin.QueryEventTypes", name);
    }

    static SemanticModel CreateModelWithoutFilin(string source)
    {
        var tree = CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Preview));
        var references = GeneratorHarness.MetadataReferences
            .Where(static reference => !string.Equals(
                reference.Display,
                typeof(global::Filin.QueryEventTypesAttribute).Assembly.Location,
                StringComparison.OrdinalIgnoreCase))
            .ToArray();
        var compilation = CSharpCompilation.Create(
            "NoFilin",
            [tree],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        return compilation.GetSemanticModel(tree);
    }
}
