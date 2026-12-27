using System.Collections.Immutable;
using System.Reflection;

using Filin.CodeFixes;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Filin.Generators.Tests;

public sealed class InvalidProjectorNameCodeFixGuardTests
{
    [Fact]
    public async Task RegisterCodeFixes_SpanOutsideAttributeExpression_DoesNothing()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [Projector("   ")]
            public sealed class KnownProjector;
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
    public async Task RegisterCodeFixes_AttributeOnNonTypeDeclaration_DoesNothing()
    {
        const string source = """
            using Filin;

            namespace Sample;

            public sealed class Container
            {
                [Projector("   ")]
                public int Value { get; init; }
            }
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var span = await GetAttributeValueSpanAsync(document);
        var diagnostic = await CreateDiagnosticAsync(document, span);
        var actions = await GetActionsAsync(document, diagnostic);

        Assert.Empty(actions);
    }

    [Fact]
    public async Task RegisterCodeFixes_ForeignAttribute_DoesNothing()
    {
        const string source = """
            using System;

            namespace Sample;

            [Obsolete("Known")]
            public sealed class KnownProjector;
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
    public async Task RegisterCodeFixes_NonConstantProjectorName_RegistersOnlyRemove()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [Projector(nameof(OtherProjector).ToLower())]
            public sealed class OtherProjector;
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var span = await GetAttributeValueSpanAsync(document);
        var diagnostic = await CreateDiagnosticAsync(document, span);
        var actions = await GetActionsAsync(document, diagnostic);

        var action = Assert.Single(actions);
        Assert.Equal(InvalidProjectorNameCodeFixProvider.RemoveProjectorAttributeEquivalenceKey, action.EquivalenceKey);
    }

    [Fact]
    public async Task RegisterCodeFixes_UnresolvedAttribute_DoesNothing()
    {
        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, """
            namespace Sample;

            [Unknown("Known")]
            public sealed class KnownProjector;
            """);
        var root = await GetRootAsync(document);
        var literal = root.DescendantNodes().OfType<LiteralExpressionSyntax>().Single();
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.InvalidProjectorNameId,
            literal.Span);
        var actions = await GetActionsAsync(document, diagnostic);

        Assert.Empty(actions);
    }

    [Fact]
    public void HasVersionArgument_WhenArgumentListIsNull_ReturnsFalse()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [Projector("Known")]
            public sealed class KnownProjector;
            """;
        var compilation = GeneratorHarness.CreateCompilation(source);
        var attribute = Microsoft.CodeAnalysis.CSharp.SyntaxFactory.Attribute(
            Microsoft.CodeAnalysis.CSharp.SyntaxFactory.ParseName("Projector"));
        var constructor = compilation
            .GetTypeByMetadataName("Filin.ProjectorAttribute")!
            .InstanceConstructors
            .Single(static ctor => ctor.Parameters.Length == 2);
        var method = typeof(InvalidProjectorNameCodeFixProvider).GetMethod(
            "HasVersionArgument",
            BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException("Method 'HasVersionArgument' was not found.");

        var result = (bool)method.Invoke(null, [attribute, constructor])!;

        Assert.False(result);
    }

    [Fact]
    public async Task RemoveAttributeAsync_WhenTargetExpressionIsNotInAttribute_ReturnsSameDocument()
    {
        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, """
            namespace Sample;

            public sealed class Plain
            {
                public int Value => 42;
            }
            """);
        var root = await GetRootAsync(document);
        var expression = root.DescendantNodes().OfType<LiteralExpressionSyntax>().Single();

        var result = await InvokeDocumentMethodAsync(
            "RemoveAttributeAsync",
            [document, expression, TestContext.Current.CancellationToken]);

        Assert.Same(document, result);
    }

    [Fact]
    public async Task MoveVersionToArgumentAsync_WhenTargetExpressionIsNotInAttribute_ReturnsSameDocument()
    {
        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, """
            using Filin;

            namespace Sample;

            [Projector("Known@1")]
            public sealed class KnownProjector
            {
                public int Value => 42;
            }
            """);
        var root = await GetRootAsync(document);
        var expression = root.DescendantNodes()
            .OfType<LiteralExpressionSyntax>()
            .Single(static literal => literal.Token.Value is int);

        var result = await InvokeDocumentMethodAsync(
            "MoveVersionToArgumentAsync",
            [document, expression, "Known", 1u, TestContext.Current.CancellationToken]);

        Assert.Same(document, result);
    }

    static async Task<Document> InvokeDocumentMethodAsync(string methodName, object?[] arguments)
    {
        var method = typeof(InvalidProjectorNameCodeFixProvider).GetMethod(
            methodName,
            BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException($"Method '{methodName}' was not found.");
        var task = method.Invoke(null, arguments) as Task<Document>
            ?? throw new InvalidOperationException($"Method '{methodName}' did not return a task.");

        return await task;
    }

    static async Task<Diagnostic> CreateDiagnosticAsync(Document document, TextSpan span) =>
        await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.InvalidProjectorNameId,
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

        await new InvalidProjectorNameCodeFixProvider().RegisterCodeFixesAsync(codeFixContext);

        return actions;
    }

    static async Task<SyntaxNode> GetRootAsync(Document document) =>
        await document.GetSyntaxRootAsync(TestContext.Current.CancellationToken)
        ?? throw new InvalidOperationException("Syntax root was not created.");

    static async Task<TextSpan> GetAttributeValueSpanAsync(Document document)
    {
        var tree = await document.GetSyntaxTreeAsync(TestContext.Current.CancellationToken)
            ?? throw new InvalidOperationException("Syntax tree was not created.");
        var attribute = CodeFixTestHelper.FindAttribute(tree, "Projector");

        return attribute.ArgumentList?.Arguments[0].Expression.Span
            ?? throw new InvalidOperationException("Attribute argument was not found.");
    }
}
