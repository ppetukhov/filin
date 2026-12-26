using System.Collections.Immutable;
using System.Reflection;

using Filin.CodeFixes;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Filin.Generators.Tests;

public sealed class UnusedCommandQueryEventTagGuardTests
{
    [Fact]
    public async Task RegisterCodeFixes_SpanOutsideEventTagExpression_DoesNothing()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            public sealed partial class CreateCourse : ICommand<CourseState>
            {
                [EventTag("missing")]
                public Guid CourseId { get; init; }
            }

            public sealed record CourseState;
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
    public async Task RegisterCodeFixes_ForeignEventTagAttribute_DoesNothing()
    {
        const string source = """
            using System;

            namespace Sample;

            public sealed class EventTagAttribute(string tag) : Attribute
            {
                public string Tag => tag;
            }

            [EventTag("foreign")]
            public sealed class Plain;
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var span = await GetAttributeValueSpanAsync(document, "EventTag");
        var diagnostic = await CreateDiagnosticAsync(document, span);
        var actions = await GetActionsAsync(document, diagnostic);

        Assert.Empty(actions);
    }

    [Fact]
    public async Task RegisterCodeFixes_DynamicTagNullConstant_RegistersOnlyRemove()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            public sealed partial class CreateCourse : ICommand<CourseState>
            {
                [EventTag(null)]
                public Guid CourseId { get; init; }
            }

            public sealed record CourseState;
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var span = await GetAttributeValueSpanAsync(document, "EventTag");
        var diagnostic = await CreateDiagnosticAsync(document, span);
        var actions = await GetActionsAsync(document, diagnostic);

        var action = Assert.Single(actions);
        Assert.Equal(UnusedCommandQueryEventTagCodeFixProvider.RemoveEventTagEquivalenceKey, action.EquivalenceKey);
    }

    [Fact]
    public async Task RegisterCodeFixes_DynamicEmptyTag_RegistersOnlyRemove()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            public sealed partial class CreateCourse : ICommand<CourseState>
            {
                [EventTag("   ")]
                public Guid CourseId { get; init; }
            }

            public sealed record CourseState;
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var span = await GetAttributeValueSpanAsync(document, "EventTag");
        var diagnostic = await CreateDiagnosticAsync(document, span);
        var actions = await GetActionsAsync(document, diagnostic);

        var action = Assert.Single(actions);
        Assert.Equal(UnusedCommandQueryEventTagCodeFixProvider.RemoveEventTagEquivalenceKey, action.EquivalenceKey);
    }

    [Fact]
    public async Task RegisterCodeFixes_TargetWithoutCommandOrQuery_RegistersOnlyRemove()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            public sealed partial class Plain
            {
                [EventTag("missing")]
                public Guid CourseId { get; init; }
            }
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var span = await GetAttributeValueSpanAsync(document, "EventTag");
        var diagnostic = await CreateDiagnosticAsync(document, span);
        var actions = await GetActionsAsync(document, diagnostic);

        var action = Assert.Single(actions);
        Assert.Equal(UnusedCommandQueryEventTagCodeFixProvider.RemoveEventTagEquivalenceKey, action.EquivalenceKey);
    }

    [Fact]
    public async Task RegisterCodeFixes_WithoutProjectorSourceTags_RegistersOnlyRemove()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            public sealed partial class CreateCourse : ICommand<CourseState>
            {
                [EventTag("missing")]
                public Guid CourseId { get; init; }
            }

            public sealed record CourseState;
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var span = await GetAttributeValueSpanAsync(document, "EventTag");
        var diagnostic = await CreateDiagnosticAsync(document, span);
        var actions = await GetActionsAsync(document, diagnostic);

        var action = Assert.Single(actions);
        Assert.Equal(UnusedCommandQueryEventTagCodeFixProvider.RemoveEventTagEquivalenceKey, action.EquivalenceKey);
    }

    [Fact]
    public void TryRemoveAttributeFromRoot_ReturnsFalse_WhenAttributeHasNoAttributeListParent()
    {
        var root = CSharpSyntaxTree.ParseText(
            "public sealed class Plain;",
            new CSharpParseOptions(LanguageVersion.Preview),
            cancellationToken: TestContext.Current.CancellationToken).GetRoot(TestContext.Current.CancellationToken);
        var detachedAttribute = SyntaxFactory.Attribute(SyntaxFactory.IdentifierName("EventTag"));

        var removed = UnusedCommandQueryEventTagCodeFixProvider.TryRemoveAttributeFromRoot(root, detachedAttribute, out var newRoot);

        Assert.False(removed);
        Assert.Null(newRoot);
    }

    [Fact]
    public void TryRemoveAttributeFromRoot_ReturnsFalse_ForUnsupportedDeclarationKind()
    {
        var root = CSharpSyntaxTree.ParseText(
            """
            public sealed class Plain
            {
                [System.Obsolete]
                public void Method() { }
            }
            """,
            new CSharpParseOptions(LanguageVersion.Preview),
            cancellationToken: TestContext.Current.CancellationToken).GetRoot(TestContext.Current.CancellationToken);
        var attribute = root.DescendantNodes().OfType<AttributeSyntax>().Single();

        var removed = UnusedCommandQueryEventTagCodeFixProvider.TryRemoveAttributeFromRoot(root, attribute, out var newRoot);

        Assert.False(removed);
        Assert.Null(newRoot);
    }

    [Fact]
    public void TryRemoveAttributeFromRoot_RemovesFirstAttributeListAndPreservesLeadingTrivia()
    {
        var root = CSharpSyntaxTree.ParseText(
            """
            // keep this comment
            [EventTag("missing")]
            [System.Obsolete]
            public sealed class Plain;
            """,
            new CSharpParseOptions(LanguageVersion.Preview),
            cancellationToken: TestContext.Current.CancellationToken).GetRoot(TestContext.Current.CancellationToken);
        var attribute = root.DescendantNodes().OfType<AttributeSyntax>().First();

        var removed = UnusedCommandQueryEventTagCodeFixProvider.TryRemoveAttributeFromRoot(root, attribute, out var newRoot);

        Assert.True(removed);
        Assert.NotNull(newRoot);
        var text = newRoot.ToFullString();
        Assert.Contains("// keep this comment", text, StringComparison.Ordinal);
        Assert.DoesNotContain("[EventTag", text, StringComparison.Ordinal);
        Assert.Contains("[System.Obsolete]", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RemoveEventTagAsync_WhenAttributeCannotBeRemoved_ReturnsSameDocument()
    {
        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, """
            namespace Sample;

            public sealed class Plain;
            """);
        var detachedAttribute = SyntaxFactory.Attribute(SyntaxFactory.IdentifierName("EventTag"));
        var method = typeof(UnusedCommandQueryEventTagCodeFixProvider).GetMethod(
            "RemoveEventTagAsync",
            BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException("RemoveEventTagAsync was not found.");
        var task = method.Invoke(null, [document, detachedAttribute, TestContext.Current.CancellationToken]) as Task<Document>
            ?? throw new InvalidOperationException("RemoveEventTagAsync did not return a task.");

        var result = await task;

        Assert.Same(document, result);
    }

    static async Task<Diagnostic> CreateDiagnosticAsync(Document document, TextSpan span) =>
        await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.UnusedCommandQueryEventTagId,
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

        await new UnusedCommandQueryEventTagCodeFixProvider().RegisterCodeFixesAsync(codeFixContext);

        return actions;
    }

    static async Task<TextSpan> GetAttributeValueSpanAsync(Document document, string attributeName)
    {
        var tree = await document.GetSyntaxTreeAsync(TestContext.Current.CancellationToken)
            ?? throw new InvalidOperationException("Syntax tree was not created.");
        var attribute = CodeFixTestHelper.FindAttribute(tree, attributeName);

        return attribute.ArgumentList?.Arguments[0].Expression.Span
            ?? throw new InvalidOperationException("Attribute argument was not found.");
    }

    static async Task<SyntaxNode> GetRootAsync(Document document) =>
        await document.GetSyntaxRootAsync(TestContext.Current.CancellationToken)
        ?? throw new InvalidOperationException("Syntax root was not created.");
}
