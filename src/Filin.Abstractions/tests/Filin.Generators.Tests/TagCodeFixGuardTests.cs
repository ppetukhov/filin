using System.Collections.Immutable;

using Filin.CodeFixes;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Filin.Generators.Tests;

public sealed class InvalidTagNameCodeFixProviderGuardTests
{
    [Fact]
    public async Task RegisterCodeFixes_SpanOutsideExpression_RegistersNothing()
    {
        const string source = "public sealed class Course;";

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var root = await GetRootAsync(document);
        var span = root.DescendantTokens().First(static token => token.IsKind(SyntaxKind.ClassKeyword)).Span;
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.InvalidTagNameId,
            span);

        var actions = await RegisterAsync(document, span, [diagnostic], new InvalidTagNameCodeFixProvider());

        Assert.Empty(actions);
    }

    [Fact]
    public async Task RegisterCodeFixes_ExpressionOutsideAttribute_RegistersNothing()
    {
        const string source = """
            public sealed class Holder
            {
                public string Value => "bad";
            }
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var root = await GetRootAsync(document);
        var span = GetLiteralSpan(root, "bad");
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.InvalidTagNameId,
            span);

        var actions = await RegisterAsync(document, span, [diagnostic], new InvalidTagNameCodeFixProvider());

        Assert.Empty(actions);
    }

    [Fact]
    public async Task RegisterCodeFixes_UnresolvedAttribute_RegistersNothing()
    {
        const string source = """
            using System;

            namespace Sample;

            [Unknown("bad")]
            public sealed class Course;
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var root = await GetRootAsync(document);
        var span = GetLiteralSpan(root, "bad");
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.InvalidTagNameId,
            span);

        var actions = await RegisterAsync(document, span, [diagnostic], new InvalidTagNameCodeFixProvider());

        Assert.Empty(actions);
    }

    [Fact]
    public async Task RegisterCodeFixes_ForeignAttribute_RegistersNothing()
    {
        const string source = """
            using System;

            namespace Sample;

            public sealed class EventTagAttribute : Attribute
            {
                public EventTagAttribute(string tag) { }
            }

            [EventTag("bad")]
            public sealed class Course;
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var root = await GetRootAsync(document);
        var span = GetLiteralSpan(root, "bad");
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.InvalidTagNameId,
            span);

        var actions = await RegisterAsync(document, span, [diagnostic], new InvalidTagNameCodeFixProvider());

        Assert.Empty(actions);
    }

    [Fact]
    public void TryGetTargetKind_UnresolvedAndForeignAttributes_ReturnsFalse()
    {
        const string unresolvedSource = """
            using System;

            namespace Sample;

            [Unknown("bad")]
            public sealed class Course;
            """;
        var (unresolvedTree, unresolvedModel) = CodeFixTestHelper.CreateSyntaxModel(unresolvedSource);
        var unresolvedAttribute = CodeFixTestHelper.FindAttribute(unresolvedTree, "Unknown");
        var unresolvedTarget = unresolvedAttribute.ArgumentList!.Arguments[0].Expression;

        var unresolvedResult = InvalidTagNameCodeFixProvider.TryGetTargetKind(
            unresolvedModel,
            unresolvedTarget,
            TestContext.Current.CancellationToken,
            out _,
            out var unresolvedConstructor);

        Assert.False(unresolvedResult);
        Assert.Null(unresolvedConstructor);

        const string foreignSource = """
            using System;

            namespace Sample;

            public sealed class QueryTagsAttribute : Attribute
            {
                public QueryTagsAttribute(params string[] tags) { }
            }

            [QueryTags("bad")]
            public sealed class Projector;
            """;
        var (foreignTree, foreignModel) = CodeFixTestHelper.CreateSyntaxModel(foreignSource);
        var foreignAttribute = CodeFixTestHelper.FindAttribute(foreignTree, "QueryTags");
        var foreignTarget = foreignAttribute.ArgumentList!.Arguments[0].Expression;

        var foreignResult = InvalidTagNameCodeFixProvider.TryGetTargetKind(
            foreignModel,
            foreignTarget,
            TestContext.Current.CancellationToken,
            out _,
            out var foreignConstructor);

        Assert.False(foreignResult);
        Assert.Null(foreignConstructor);
    }

    [Fact]
    public async Task RegisterCodeFixes_NullTagValue_OffersOnlyRemove()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventTag(null)]
            public sealed class Course;
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var root = await GetRootAsync(document);
        var span = root.DescendantNodes()
            .OfType<LiteralExpressionSyntax>()
            .Single(static node => node.IsKind(SyntaxKind.NullLiteralExpression))
            .Span;
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.InvalidTagNameId,
            span);

        var actions = await RegisterAsync(document, span, [diagnostic], new InvalidTagNameCodeFixProvider());

        var action = Assert.Single(actions);
        Assert.Equal(InvalidTagNameCodeFixProvider.RemoveInvalidEventTagEquivalenceKey, action.EquivalenceKey);
    }

    [Fact]
    public async Task RegisterCodeFixes_NonConstantTagValue_OffersOnlyRemove()
    {
        const string source = """
            using Filin;

            namespace Sample;

            public static class TagNames
            {
                public static readonly string Bad = "bad:";
            }

            [EventTag(TagNames.Bad)]
            public sealed class Course;
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var root = await GetRootAsync(document);
        var span = root.DescendantNodes()
            .OfType<MemberAccessExpressionSyntax>()
            .First(static expression => string.Equals(expression.ToString(), "TagNames.Bad", StringComparison.Ordinal))
            .Span;
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.InvalidTagNameId,
            span);

        var actions = await RegisterAsync(document, span, [diagnostic], new InvalidTagNameCodeFixProvider());

        var action = Assert.Single(actions);
        Assert.Equal(InvalidTagNameCodeFixProvider.RemoveInvalidEventTagEquivalenceKey, action.EquivalenceKey);
    }

    [Theory]
    [InlineData(":")]
    [InlineData("valid")]
    public async Task RegisterCodeFixes_SanitizedEmptyOrUnchanged_OffersOnlyRemove(string rawTag)
    {
        var source = $$"""
            using Filin;

            namespace Sample;

            [EventTag("{{rawTag}}")]
            public sealed class Course;
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var root = await GetRootAsync(document);
        var span = GetLiteralSpan(root, rawTag);
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.InvalidTagNameId,
            span);

        var actions = await RegisterAsync(document, span, [diagnostic], new InvalidTagNameCodeFixProvider());

        var action = Assert.Single(actions);
        Assert.Equal(InvalidTagNameCodeFixProvider.RemoveInvalidEventTagEquivalenceKey, action.EquivalenceKey);
    }

    [Fact]
    public void TryGetTargetKind_QueryTagParametersWithoutArgumentList_ReturnsFalseFromIsFromArgument()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryTagParameters]
            public sealed class Projector;
            """;
        var (tree, model) = CodeFixTestHelper.CreateSyntaxModel(source);
        var attribute = CodeFixTestHelper.FindAttribute(tree, "QueryTagParameters");

        var result = InvalidTagNameCodeFixProvider.TryGetTargetKind(
            model,
            attribute.Name,
            TestContext.Current.CancellationToken,
            out var kind,
            out var constructor);

        Assert.True(result);
        Assert.Equal(InvalidTagTargetKind.QueryTagParameters, kind);
        Assert.NotNull(constructor);
    }

    [Fact]
    public void TryGetTargetKind_TargetIsAttributeName_ReturnsFalseFromIsFromArgument()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryTagParameters(1, "student")]
            public sealed class Projector;
            """;
        var (tree, model) = CodeFixTestHelper.CreateSyntaxModel(source);
        var attribute = CodeFixTestHelper.FindAttribute(tree, "QueryTagParameters");

        var result = InvalidTagNameCodeFixProvider.TryGetTargetKind(
            model,
            attribute.Name,
            TestContext.Current.CancellationToken,
            out var kind,
            out var constructor);

        Assert.True(result);
        Assert.Equal(InvalidTagTargetKind.QueryTagParameters, kind);
        Assert.NotNull(constructor);
    }

    [Fact]
    public void TryGetTargetKind_NonFromNamedArgument_ReturnsQueryTagParameters()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryTagParameters(1, "student", NotFrom = "bad")]
            public sealed class Projector;
            """;
        var (tree, model) = CodeFixTestHelper.CreateSyntaxModel(source);
        var attribute = CodeFixTestHelper.FindAttribute(tree, "QueryTagParameters");
        var target = attribute.DescendantNodes()
            .OfType<LiteralExpressionSyntax>()
            .First(static node => node.Token.ValueText == "bad");

        var result = InvalidTagNameCodeFixProvider.TryGetTargetKind(
            model,
            target,
            TestContext.Current.CancellationToken,
            out var kind,
            out var constructor);

        Assert.True(result);
        Assert.Equal(InvalidTagTargetKind.QueryTagParameters, kind);
        Assert.NotNull(constructor);
    }

    [Fact]
    public void TryRemoveFromArgument_TargetOutsideAttribute_ReturnsFalse()
    {
        const string source = """
            public sealed class Holder
            {
                public string Value => "bad";
            }
            """;
        var (tree, _) = CodeFixTestHelper.CreateSyntaxModel(source);
        var root = tree.GetRoot(TestContext.Current.CancellationToken);
        var target = root.DescendantNodes()
            .OfType<LiteralExpressionSyntax>()
            .Single(static node => node.Token.ValueText == "bad");

        var result = InvalidTagNameCodeFixProvider.TryRemoveFromArgument(root, target, out var newRoot);

        Assert.False(result);
        Assert.Null(newRoot);
    }

    [Fact]
    public void TryRemoveFromArgument_AttributeWithoutArgumentList_ReturnsFalse()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryTagParameters]
            public sealed class Projector;
            """;
        var (tree, _) = CodeFixTestHelper.CreateSyntaxModel(source);
        var root = tree.GetRoot(TestContext.Current.CancellationToken);
        var attribute = CodeFixTestHelper.FindAttribute(tree, "QueryTagParameters");

        var result = InvalidTagNameCodeFixProvider.TryRemoveFromArgument(root, attribute.Name, out var newRoot);

        Assert.False(result);
        Assert.Null(newRoot);
    }

    [Fact]
    public void TryRemoveFromArgument_NonFromNamedArgument_ReturnsFalse()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryTagParameters(1, "student", NotFrom = "bad")]
            public sealed class Projector;
            """;
        var (tree, _) = CodeFixTestHelper.CreateSyntaxModel(source);
        var root = tree.GetRoot(TestContext.Current.CancellationToken);
        var attribute = CodeFixTestHelper.FindAttribute(tree, "QueryTagParameters");
        var target = attribute.DescendantNodes()
            .OfType<LiteralExpressionSyntax>()
            .First(static node => node.Token.ValueText == "bad");

        var result = InvalidTagNameCodeFixProvider.TryRemoveFromArgument(root, target, out var newRoot);

        Assert.False(result);
        Assert.Null(newRoot);
    }

    [Fact]
    public void TryRemoveFromArgument_PositionalArgument_ReturnsFalse()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryTagParameters(1, "student")]
            public sealed class Projector;
            """;
        var (tree, _) = CodeFixTestHelper.CreateSyntaxModel(source);
        var root = tree.GetRoot(TestContext.Current.CancellationToken);
        var attribute = CodeFixTestHelper.FindAttribute(tree, "QueryTagParameters");
        var target = attribute.DescendantNodes()
            .OfType<LiteralExpressionSyntax>()
            .Single(static node => node.Token.ValueText == "student");

        var result = InvalidTagNameCodeFixProvider.TryRemoveFromArgument(root, target, out var newRoot);

        Assert.False(result);
        Assert.Null(newRoot);
    }

    [Fact]
    public void TryRemoveTagInRoot_EventTagTargetOutsideAttribute_ReturnsFalse()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventTag("bad")]
            public sealed class Course;

            public sealed class Holder
            {
                public string Value => "outside";
            }
            """;
        var (tree, model) = CodeFixTestHelper.CreateSyntaxModel(source);
        var root = tree.GetRoot(TestContext.Current.CancellationToken);
        var attribute = CodeFixTestHelper.FindAttribute(tree, "EventTag");
        var constructor = CodeFixTestHelper.GetAttributeConstructor(model, attribute);
        var target = root.DescendantNodes()
            .OfType<LiteralExpressionSyntax>()
            .Single(static node => node.Token.ValueText == "outside");

        var result = InvalidTagNameCodeFixProvider.TryRemoveTagInRoot(
            root,
            target,
            InvalidTagTargetKind.EventTag,
            constructor,
            out var newRoot);

        Assert.False(result);
        Assert.Null(newRoot);
    }

    [Fact]
    public async Task RemoveTagAsync_TargetOutsideAttribute_ReturnsSameDocument()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventTag("bad")]
            public sealed class Course;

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

        var result = await InvalidTagNameCodeFixProvider.RemoveTagAsync(
            document,
            target,
            InvalidTagTargetKind.EventTag,
            TestContext.Current.CancellationToken);

        Assert.Same(document, result);
    }

    [Fact]
    public async Task RemoveTagAsync_UnresolvedAttribute_ReturnsSameDocument()
    {
        const string source = """
            using System;

            namespace Sample;

            [Unknown("bad")]
            public sealed class Course;
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var root = await GetRootAsync(document);
        var target = root.DescendantNodes()
            .OfType<LiteralExpressionSyntax>()
            .Single(static node => node.Token.ValueText == "bad");

        var result = await InvalidTagNameCodeFixProvider.RemoveTagAsync(
            document,
            target,
            InvalidTagTargetKind.QueryTags,
            TestContext.Current.CancellationToken);

        Assert.Same(document, result);
    }

    [Fact]
    public async Task RemoveTagAsync_TargetNotRemovableFromArguments_ReturnsSameDocument()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryTags("bad" + "tag")]
            public sealed class Projector;
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var root = await GetRootAsync(document);
        var target = root.DescendantNodes()
            .OfType<LiteralExpressionSyntax>()
            .First(static node => node.Token.ValueText == "bad");

        var result = await InvalidTagNameCodeFixProvider.RemoveTagAsync(
            document,
            target,
            InvalidTagTargetKind.QueryTags,
            TestContext.Current.CancellationToken);

        Assert.Same(document, result);
    }

    static async Task<List<CodeAction>> RegisterAsync(
        Document document,
        TextSpan span,
        ImmutableArray<Diagnostic> diagnostics,
        CodeFixProvider provider)
    {
        var actions = new List<CodeAction>();
        var context = new CodeFixContext(
            document,
            span,
            diagnostics,
            (action, _) => actions.Add(action),
            TestContext.Current.CancellationToken);

        await provider.RegisterCodeFixesAsync(context);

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

public sealed class AttributeValueCodeFixHelperGuardTests
{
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

        var target = AttributeValueCodeFixHelper.FindTargetExpression(
            root,
            TextSpan.FromBounds(start, end));

        Assert.IsType<LiteralExpressionSyntax>(target);
    }

    [Fact]
    public void TryRemoveValueFromRoot_AttributeWithoutArgumentList_ReturnsFalse()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryTags]
            public sealed class Projector;
            """;
        var (tree, model) = CodeFixTestHelper.CreateSyntaxModel(source);
        var root = tree.GetRoot(TestContext.Current.CancellationToken);
        var attribute = CodeFixTestHelper.FindAttribute(tree, "QueryTags");
        var constructor = CodeFixTestHelper.GetAttributeConstructor(model, attribute);

        var result = AttributeValueCodeFixHelper.TryRemoveValueFromRoot(
            root,
            attribute.Name,
            constructor,
            out var newRoot);

        Assert.False(result);
        Assert.Null(newRoot);
    }

    [Fact]
    public void TryRemoveValueFromRoot_TargetNotInArguments_ReturnsFalse()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryTags("Known" + "Tag")]
            public sealed class Projector;
            """;
        var (tree, model) = CodeFixTestHelper.CreateSyntaxModel(source);
        var root = tree.GetRoot(TestContext.Current.CancellationToken);
        var attribute = CodeFixTestHelper.FindAttribute(tree, "QueryTags");
        var constructor = CodeFixTestHelper.GetAttributeConstructor(model, attribute);
        var target = attribute.DescendantNodes().OfType<LiteralExpressionSyntax>().First();

        var result = AttributeValueCodeFixHelper.TryRemoveValueFromRoot(root, target, constructor, out var newRoot);

        Assert.False(result);
        Assert.Null(newRoot);
    }

    [Fact]
    public void TryRemoveValueFromRoot_ArrayInitializerWithoutTarget_ReturnsFalse()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryTags(new[] { "Known" })]
            public sealed class Projector;
            """;
        var (tree, model) = CodeFixTestHelper.CreateSyntaxModel(source);
        var root = tree.GetRoot(TestContext.Current.CancellationToken);
        var attribute = CodeFixTestHelper.FindAttribute(tree, "QueryTags");
        var constructor = CodeFixTestHelper.GetAttributeConstructor(model, attribute);

        var result = AttributeValueCodeFixHelper.TryRemoveValueFromRoot(
            root,
            attribute.Name,
            constructor,
            out var newRoot);

        Assert.False(result);
        Assert.Null(newRoot);
    }

    [Fact]
    public void TryRemoveValueFromRoot_ArrayWithoutInitializer_ReturnsFalse()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryTags("Known")]
            public sealed class ValidProjector;

            [QueryTags(new string[1])]
            public sealed class InvalidProjector;
            """;
        var (tree, model) = CodeFixTestHelper.CreateSyntaxModel(source);
        var root = tree.GetRoot(TestContext.Current.CancellationToken);
        var validAttribute = CodeFixTestHelper.FindAttribute(tree, "QueryTags", 0);
        var invalidAttribute = CodeFixTestHelper.FindAttribute(tree, "QueryTags", 1);
        var constructor = CodeFixTestHelper.GetAttributeConstructor(model, validAttribute);

        var result = AttributeValueCodeFixHelper.TryRemoveValueFromRoot(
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
        var detachedAttribute = SyntaxFactory.Attribute(SyntaxFactory.IdentifierName("EventTag"));

        var result = AttributeValueCodeFixHelper.TryRemoveAttributeFromRoot(root, detachedAttribute, out var newRoot);

        Assert.False(result);
        Assert.Null(newRoot);
    }

    [Fact]
    public void TryRemoveAttributeFromRoot_AttributeOnLocalDeclaration_ReturnsFalse()
    {
        const string source = """
            public sealed class Container
            {
                public void Handle()
                {
                    [System.Obsolete]
                    int value = 1;
                }
            }
            """;
        var (tree, _) = CodeFixTestHelper.CreateSyntaxModel(source);
        var root = tree.GetRoot(TestContext.Current.CancellationToken);
        var attribute = CodeFixTestHelper.FindAttribute(tree, "Obsolete");

        var result = AttributeValueCodeFixHelper.TryRemoveAttributeFromRoot(root, attribute, out var newRoot);

        Assert.False(result);
        Assert.Null(newRoot);
    }

    [Fact]
    public void TryRemoveAttributeFromRoot_ParameterWithSharedList_RemovesOnlyTarget()
    {
        const string source = """
            using Filin;

            namespace Sample;

            public sealed record Course([EventTag(":"), System.Obsolete] System.Guid Id);
            """;
        var (tree, _) = CodeFixTestHelper.CreateSyntaxModel(source);
        var root = tree.GetRoot(TestContext.Current.CancellationToken);
        var attribute = CodeFixTestHelper.FindAttribute(tree, "EventTag");

        var result = AttributeValueCodeFixHelper.TryRemoveAttributeFromRoot(root, attribute, out var newRoot);

        Assert.True(result);
        Assert.NotNull(newRoot);
        var text = newRoot!.ToFullString();
        Assert.DoesNotContain("EventTag", text, StringComparison.Ordinal);
        Assert.Contains("Obsolete", text, StringComparison.Ordinal);
        Assert.Contains("Guid Id", text, StringComparison.Ordinal);
    }
}

public sealed class QueryTagCodeFixProvidersGuardTests
{
    [Fact]
    public async Task QueryTags_SpanOutsideExpression_RegistersNothing()
    {
        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, "public sealed class Projector;");
        var provider = new QueryTagsCodeFixProvider();

        var root = await GetRootAsync(document);
        var span = root.DescendantTokens().First(static token => token.IsKind(SyntaxKind.ClassKeyword)).Span;
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.UnmatchedQueryTagId,
            span);
        var outsideActions = await RegisterAsync(document, span, [diagnostic], provider);

        Assert.Empty(outsideActions);
    }

    [Fact]
    public async Task QueryTags_AttributeOnPropertyOrForeignAttribute_RegistersNothing()
    {
        var provider = new QueryTagsCodeFixProvider();

        const string propertySource = """
            using Filin;

            namespace Sample;

            public sealed class Container
            {
                [QueryTags("bad")]
                public string Name { get; }
            }
            """;
        using var propertyWorkspace = new AdhocWorkspace();
        var propertyDocument = QueryTagTestHelper.CreateDocument(propertyWorkspace, propertySource);
        var propertyRoot = await GetRootAsync(propertyDocument);
        var propertySpan = GetLiteralSpan(propertyRoot, "bad");
        var propertyDiagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            propertyDocument,
            DiagnosticDescriptors.UnmatchedQueryTagId,
            propertySpan);
        var propertyActions = await RegisterAsync(
            propertyDocument,
            propertySpan,
            [propertyDiagnostic],
            provider);

        const string foreignSource = """
            using System;

            namespace Sample;

            public sealed class QueryTagsAttribute : Attribute
            {
                public QueryTagsAttribute(params string[] tags) { }
            }

            [QueryTags("bad")]
            public sealed class Projector;
            """;
        using var foreignWorkspace = new AdhocWorkspace();
        var foreignDocument = QueryTagTestHelper.CreateDocument(foreignWorkspace, foreignSource);
        var foreignRoot = await GetRootAsync(foreignDocument);
        var foreignSpan = GetLiteralSpan(foreignRoot, "bad");
        var foreignDiagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            foreignDocument,
            DiagnosticDescriptors.UnmatchedQueryTagId,
            foreignSpan);
        var foreignActions = await RegisterAsync(
            foreignDocument,
            foreignSpan,
            [foreignDiagnostic],
            provider);

        Assert.Empty(propertyActions);
        Assert.Empty(foreignActions);
    }

    [Fact]
    public async Task QueryTags_RemoveValueAsyncFailure_ReturnsOriginalDocument()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryTags("missing" + "")]
            public sealed class Projector;
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var root = await GetRootAsync(document);
        var span = root.DescendantNodes()
            .OfType<LiteralExpressionSyntax>()
            .First(static node => node.Token.ValueText == "missing")
            .Span;
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.UnmatchedQueryTagId,
            span);
        var actions = await RegisterAsync(document, span, [diagnostic], new QueryTagsCodeFixProvider());
        var action = Assert.Single(actions);
        Assert.Equal(QueryTagsCodeFixProvider.RemoveQueryTagEquivalenceKey, action.EquivalenceKey);

        var text = await ApplyActionAndGetTextAsync(action, document);

        Assert.Equal(source, text);
    }

    [Fact]
    public async Task QueryTagParameters_SpanOutsideExpression_RegistersNothing()
    {
        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, "public sealed class Projector;");
        var provider = new QueryTagParametersCodeFixProvider();

        var root = await GetRootAsync(document);
        var span = root.DescendantTokens().First(static token => token.IsKind(SyntaxKind.ClassKeyword)).Span;
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.UnmatchedQueryTagParameterId,
            span);
        var outsideActions = await RegisterAsync(document, span, [diagnostic], provider);

        Assert.Empty(outsideActions);
    }

    [Fact]
    public async Task QueryTagParameters_AttributeOnPropertyOrForeignAttribute_RegistersNothing()
    {
        var provider = new QueryTagParametersCodeFixProvider();

        const string propertySource = """
            using Filin;

            namespace Sample;

            public sealed class Container
            {
                [QueryTagParameters("bad")]
                public string Name { get; }
            }
            """;
        using var propertyWorkspace = new AdhocWorkspace();
        var propertyDocument = QueryTagTestHelper.CreateDocument(propertyWorkspace, propertySource);
        var propertyRoot = await GetRootAsync(propertyDocument);
        var propertySpan = GetLiteralSpan(propertyRoot, "bad");
        var propertyDiagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            propertyDocument,
            DiagnosticDescriptors.UnmatchedQueryTagParameterId,
            propertySpan);
        var propertyActions = await RegisterAsync(
            propertyDocument,
            propertySpan,
            [propertyDiagnostic],
            provider);

        const string foreignSource = """
            using System;

            namespace Sample;

            public sealed class QueryTagParametersAttribute : Attribute
            {
                public QueryTagParametersAttribute(params string[] parameters) { }
            }

            [QueryTagParameters("bad")]
            public sealed class Projector;
            """;
        using var foreignWorkspace = new AdhocWorkspace();
        var foreignDocument = QueryTagTestHelper.CreateDocument(foreignWorkspace, foreignSource);
        var foreignRoot = await GetRootAsync(foreignDocument);
        var foreignSpan = GetLiteralSpan(foreignRoot, "bad");
        var foreignDiagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            foreignDocument,
            DiagnosticDescriptors.UnmatchedQueryTagParameterId,
            foreignSpan);
        var foreignActions = await RegisterAsync(
            foreignDocument,
            foreignSpan,
            [foreignDiagnostic],
            provider);

        Assert.Empty(propertyActions);
        Assert.Empty(foreignActions);
    }

    [Fact]
    public async Task QueryTagParameters_RemoveValueAsyncFailure_ReturnsOriginalDocument()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryTagParameters("missing" + "")]
            public sealed class Projector;
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var root = await GetRootAsync(document);
        var span = root.DescendantNodes()
            .OfType<LiteralExpressionSyntax>()
            .First(static node => node.Token.ValueText == "missing")
            .Span;
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.UnmatchedQueryTagParameterId,
            span);
        var actions = await RegisterAsync(document, span, [diagnostic], new QueryTagParametersCodeFixProvider());
        var action = Assert.Single(actions);
        Assert.Equal(QueryTagParametersCodeFixProvider.RemoveQueryTagParameterEquivalenceKey, action.EquivalenceKey);

        var text = await ApplyActionAndGetTextAsync(action, document);

        Assert.Equal(source, text);
    }

    static async Task<List<CodeAction>> RegisterAsync(
        Document document,
        TextSpan span,
        ImmutableArray<Diagnostic> diagnostics,
        CodeFixProvider provider)
    {
        var actions = new List<CodeAction>();
        var context = new CodeFixContext(
            document,
            span,
            diagnostics,
            (action, _) => actions.Add(action),
            TestContext.Current.CancellationToken);

        await provider.RegisterCodeFixesAsync(context);

        return actions;
    }

    static async Task<string> ApplyActionAndGetTextAsync(CodeAction action, Document document)
    {
        var operations = await action.GetOperationsAsync(TestContext.Current.CancellationToken);
        var changedSolution = operations.OfType<ApplyChangesOperation>().Single().ChangedSolution;
        var changedDocument = changedSolution.GetDocument(document.Id)
            ?? throw new InvalidOperationException("Fixed document was not found.");

        return (await changedDocument.GetTextAsync(TestContext.Current.CancellationToken)).ToString();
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
