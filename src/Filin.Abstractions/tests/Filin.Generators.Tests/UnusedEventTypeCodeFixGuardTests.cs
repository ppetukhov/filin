using System.Collections.Immutable;
using System.Reflection;

using Filin.CodeFixes;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Filin.Generators.Tests;

public sealed class UnusedEventTypeCodeFixGuardTests
{
    [Fact]
    public async Task RegisterCodeFixes_SpanOutsideAttribute_DoesNothing()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("Unused")]
            public sealed class UnusedEvent;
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
            using System;

            namespace Sample;

            public sealed class Container
            {
                [Obsolete("Unused")]
                public int Value { get; init; }
            }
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
    public async Task RegisterCodeFixes_ForeignAttributeOnType_DoesNothing()
    {
        const string source = """
            using System;

            namespace Sample;

            [Obsolete("Unused")]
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
    public async Task RemoveAttributeAsync_WhenSpanIsOutsideAttribute_ReturnsSameDocument()
    {
        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, """
            using Filin;

            namespace Sample;

            [EventType("Unused")]
            public sealed class UnusedEvent;
            """);
        var root = await GetRootAsync(document);
        var method = typeof(UnusedEventTypeCodeFixProvider).GetMethod(
            "RemoveAttributeAsync",
            BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException("RemoveAttributeAsync was not found.");
        var task = method.Invoke(
            null,
            [document, root.GetFirstToken().Span, TestContext.Current.CancellationToken]) as Task<Document>
            ?? throw new InvalidOperationException("RemoveAttributeAsync did not return a task.");

        var result = await task;

        Assert.Same(document, result);
    }

    static async Task<Diagnostic> CreateDiagnosticAsync(Document document, TextSpan span) =>
        await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.UnusedEventTypeId,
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

        await new UnusedEventTypeCodeFixProvider().RegisterCodeFixesAsync(codeFixContext);

        return actions;
    }

    static async Task<SyntaxNode> GetRootAsync(Document document) =>
        await document.GetSyntaxRootAsync(TestContext.Current.CancellationToken)
        ?? throw new InvalidOperationException("Syntax root was not created.");
}
