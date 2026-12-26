using System.Collections.Immutable;

using Filin.CodeFixes;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Filin.Generators.Tests;

public sealed class MissingQueryEventTypesCodeFixProviderGuardTests
{
    [Fact]
    public async Task RegisterCodeFixes_SpanOutsideAttribute_RegistersNothing()
    {
        const string source = "public sealed class Projector;";

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var root = await GetRootAsync(document);
        var span = root.DescendantTokens().First(static token => token.IsKind(SyntaxKind.ClassKeyword)).Span;
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.MissingQueryEventTypesId,
            span);

        var actions = await RegisterAsync(document, span, [diagnostic]);

        Assert.Empty(actions);
    }

    [Fact]
    public async Task RegisterCodeFixes_AttributeNotOnTypeDeclaration_RegistersNothing()
    {
        const string source = """
            using Filin;

            namespace Sample;

            public sealed class Container
            {
                [QueryTags("course")]
                public string Name { get; }
            }
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var root = await GetRootAsync(document);
        var span = GetLiteralSpan(root, "course");
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.MissingQueryEventTypesId,
            span);

        var actions = await RegisterAsync(document, span, [diagnostic]);

        Assert.Empty(actions);
    }

    [Fact]
    public async Task RegisterCodeFixes_ForeignQueryAttributes_RegistersNothing()
    {
        const string queryTagsSource = """
            using System;

            namespace Sample;

            public sealed class QueryTagsAttribute : Attribute
            {
                public QueryTagsAttribute(params string[] tags) { }
            }

            [QueryTags("course")]
            public sealed class Projector;
            """;
        const string queryTagParametersSource = """
            using System;

            namespace Sample;

            public sealed class QueryTagParametersAttribute : Attribute
            {
                public QueryTagParametersAttribute(params string[] parameters) { }
            }

            [QueryTagParameters("course")]
            public sealed class Projector;
            """;

        string[] sources = [queryTagsSource, queryTagParametersSource];

        foreach (var source in sources)
        {
            using var workspace = new AdhocWorkspace();
            var document = QueryTagTestHelper.CreateDocument(workspace, source);
            var root = await GetRootAsync(document);
            var span = GetLiteralSpan(root, "course");
            var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
                document,
                DiagnosticDescriptors.MissingQueryEventTypesId,
                span);

            var actions = await RegisterAsync(document, span, [diagnostic]);

            Assert.Empty(actions);
        }
    }

    [Fact]
    public async Task RegisterCodeFixes_NonConstantQueryId_RegistersNothing()
    {
        const string source = """
            using Filin;

            namespace Sample;

            public static class Ids
            {
                public static readonly int Value = 1;
            }

            [QueryTags(Ids.Value, "course")]
            public sealed class Projector;
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var root = await GetRootAsync(document);
        var span = GetLiteralSpan(root, "course");
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.MissingQueryEventTypesId,
            span);

        var actions = await RegisterAsync(document, span, [diagnostic]);

        Assert.Empty(actions);
    }

    [Fact]
    public void FindTargetAttribute_TokenSpanFallback_ReturnsAttribute()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryTags("course")]
            public sealed class Projector;
            """;
        var (tree, _) = CodeFixTestHelper.CreateSyntaxModel(source);
        var root = tree.GetRoot(TestContext.Current.CancellationToken);
        var attribute = CodeFixTestHelper.FindAttribute(tree, "QueryTags");
        var literal = attribute.DescendantNodes().OfType<LiteralExpressionSyntax>().Single();

        var target = MissingQueryEventTypesCodeFixProvider.FindTargetAttribute(root, literal.Span);

        Assert.Same(attribute, target);
    }

    [Fact]
    public void FindTargetAttribute_SpanOutsideAttribute_ReturnsNull()
    {
        var (tree, _) = CodeFixTestHelper.CreateSyntaxModel("public sealed class Projector;");
        var root = tree.GetRoot(TestContext.Current.CancellationToken);
        var span = root.DescendantTokens().First(static token => token.IsKind(SyntaxKind.ClassKeyword)).Span;

        var target = MissingQueryEventTypesCodeFixProvider.FindTargetAttribute(root, span);

        Assert.Null(target);
    }

    [Fact]
    public void TryGetQueryAttributeConstructor_MissingOrForeignAttributes_ReturnsFalse()
    {
        const string foreignQueryTagsSource = """
            using System;

            namespace Sample;

            public sealed class QueryTagsAttribute : Attribute
            {
                public QueryTagsAttribute(params string[] tags) { }
            }

            [QueryTags("course")]
            public sealed class Projector;
            """;
        var (foreignQueryTagsTree, foreignQueryTagsModel) = CodeFixTestHelper.CreateSyntaxModel(foreignQueryTagsSource);
        var foreignQueryTagsAttribute = CodeFixTestHelper.FindAttribute(foreignQueryTagsTree, "QueryTags");

        var foreignQueryTagsResult = MissingQueryEventTypesCodeFixProvider.TryGetQueryAttributeConstructor(
            foreignQueryTagsModel,
            foreignQueryTagsAttribute,
            TestContext.Current.CancellationToken,
            out _);

        const string foreignQueryTagParametersSource = """
            using System;

            namespace Sample;

            public sealed class QueryTagParametersAttribute : Attribute
            {
                public QueryTagParametersAttribute(params string[] parameters) { }
            }

            [QueryTagParameters("course")]
            public sealed class Projector;
            """;
        var (foreignQueryTagParametersTree, foreignQueryTagParametersModel) = CodeFixTestHelper.CreateSyntaxModel(foreignQueryTagParametersSource);
        var foreignQueryTagParametersAttribute = CodeFixTestHelper.FindAttribute(foreignQueryTagParametersTree, "QueryTagParameters");

        var foreignQueryTagParametersResult = MissingQueryEventTypesCodeFixProvider.TryGetQueryAttributeConstructor(
            foreignQueryTagParametersModel,
            foreignQueryTagParametersAttribute,
            TestContext.Current.CancellationToken,
            out _);

        var missingModel = CreateModelWithoutFilin("""
            namespace Sample;

            [System.Obsolete]
            public sealed class Projector;
            """);
        var missingAttribute = CodeFixTestHelper.FindAttribute(missingModel.SyntaxTree, "Obsolete");

        var missingResult = MissingQueryEventTypesCodeFixProvider.TryGetQueryAttributeConstructor(
            missingModel,
            missingAttribute,
            TestContext.Current.CancellationToken,
            out _);

        Assert.False(foreignQueryTagsResult);
        Assert.False(foreignQueryTagParametersResult);
        Assert.False(missingResult);
    }

    [Fact]
    public void TryGetQueryAttributeConstructor_UnresolvedAttribute_ReturnsFalse()
    {
        const string source = """
            [Unknown("course")]
            public sealed class Projector;
            """;
        var (tree, model) = CodeFixTestHelper.CreateSyntaxModel(source);
        var attribute = CodeFixTestHelper.FindAttribute(tree, "Unknown");

        var result = MissingQueryEventTypesCodeFixProvider.TryGetQueryAttributeConstructor(
            model,
            attribute,
            TestContext.Current.CancellationToken,
            out _);

        Assert.False(result);
    }

    [Fact]
    public void GetQueryAttributeName_WithoutAttributeSuffix_ReturnsTypeName()
    {
        const string source = """
            namespace Sample;

            public sealed class QueryTags;

            public sealed class QueryTagsAttribute;
            """;
        var (_, model) = CodeFixTestHelper.CreateSyntaxModel(source);
        var plainType = model.Compilation.GetTypeByMetadataName("Sample.QueryTags")
            ?? throw new InvalidOperationException("Type was not found.");
        var attributeType = model.Compilation.GetTypeByMetadataName("Sample.QueryTagsAttribute")
            ?? throw new InvalidOperationException("Type was not found.");

        Assert.Equal("QueryTags", MissingQueryEventTypesCodeFixProvider.GetQueryAttributeName(plainType));
        Assert.Equal("QueryTags", MissingQueryEventTypesCodeFixProvider.GetQueryAttributeName(attributeType));
    }

    [Fact]
    public void AddQueryEventTypes_ParentNotTypeDeclaration_ReturnsNull()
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

        var result = MissingQueryEventTypesCodeFixProvider.AddQueryEventTypes(
            root,
            attribute,
            1,
            "QueryEventTypes");

        Assert.Null(result);
    }

    [Fact]
    public async Task AddQueryEventTypesAsync_ParentNotTypeDeclaration_ReturnsSameDocument()
    {
        const string source = """
            using Filin;

            namespace Sample;

            public sealed class Container
            {
                [QueryTags("course")]
                public void Handle() { }
            }
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var attribute = CodeFixTestHelper.FindAttribute(
            await GetSyntaxTreeAsync(document),
            "QueryTags");

        var result = await MissingQueryEventTypesCodeFixProvider.AddQueryEventTypesAsync(
            document,
            attribute,
            1,
            TestContext.Current.CancellationToken);

        Assert.Same(document, result);
    }

    [Fact]
    public async Task ChangeQueryIdAsync_InvalidQueryIdArgument_ReturnsSameDocument()
    {
        const string source = """
            using Filin;

            namespace Sample;

            public static class Ids
            {
                public static readonly int Value = 1;
            }

            [QueryTags(Ids.Value, "course")]
            public sealed class Projector;

            [QueryTags(1, "course")]
            public sealed class ValidProjector;
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var tree = await GetSyntaxTreeAsync(document);
        var model = await GetModelAsync(document);
        var attribute = CodeFixTestHelper.FindAttribute(tree, "QueryTags", 0);
        var validAttribute = CodeFixTestHelper.FindAttribute(tree, "QueryTags", 1);
        var constructor = CodeFixTestHelper.GetAttributeConstructor(model, validAttribute);

        var result = await MissingQueryEventTypesCodeFixProvider.ChangeQueryIdAsync(
            document,
            attribute,
            constructor,
            2,
            TestContext.Current.CancellationToken);

        Assert.Same(document, result);
    }

    [Fact]
    public async Task RemoveAttributeAsync_AttributeNotRemovable_ReturnsSameDocument()
    {
        const string source = """
            public sealed class Container
            {
                [System.Obsolete]
                public void Handle() { }
            }
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var tree = await GetSyntaxTreeAsync(document);
        var attribute = CodeFixTestHelper.FindAttribute(tree, "Obsolete");

        var result = await MissingQueryEventTypesCodeFixProvider.RemoveAttributeAsync(
            document,
            attribute,
            TestContext.Current.CancellationToken);

        Assert.Same(document, result);
    }

    [Fact]
    public void ChangeQueryId_InvalidArgumentIndexes_InsertsQueryIdArgument()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryTags("course")]
            public sealed class Projector;
            """;
        var (tree, _) = CodeFixTestHelper.CreateSyntaxModel(source);
        var root = tree.GetRoot(TestContext.Current.CancellationToken);
        var attribute = CodeFixTestHelper.FindAttribute(tree, "QueryTags");

        int?[] indexes = [null, -1, 99];

        foreach (var index in indexes)
        {
            var updatedRoot = MissingQueryEventTypesCodeFixProvider.ChangeQueryId(root, attribute, index, 2);
            var updatedAttribute = updatedRoot!.DescendantNodes().OfType<AttributeSyntax>().Single();
            var arguments = updatedAttribute.ArgumentList!.Arguments;

            Assert.Equal(2, arguments.Count);
            Assert.Equal("2", arguments[0].Expression.ToString());
            Assert.Equal("\"course\"", arguments[1].Expression.ToString());
        }
    }

    [Fact]
    public void ChangeQueryId_AttributeWithoutArgumentList_InsertsQueryIdArgument()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryTags]
            public sealed class Projector;
            """;
        var (tree, _) = CodeFixTestHelper.CreateSyntaxModel(source);
        var root = tree.GetRoot(TestContext.Current.CancellationToken);
        var attribute = CodeFixTestHelper.FindAttribute(tree, "QueryTags");

        var updatedRoot = MissingQueryEventTypesCodeFixProvider.ChangeQueryId(root, attribute, null, 2);
        var updatedAttribute = updatedRoot!.DescendantNodes().OfType<AttributeSyntax>().Single();
        var arguments = updatedAttribute.ArgumentList!.Arguments;

        var argument = Assert.Single(arguments);
        Assert.Equal("2", argument.Expression.ToString());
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

        await new MissingQueryEventTypesCodeFixProvider().RegisterCodeFixesAsync(context);

        return actions;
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
