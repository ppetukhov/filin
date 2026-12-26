using System.Collections.Immutable;

using Filin.CodeFixes;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;

namespace Filin.Generators.Tests;

public sealed class MissingProjectorQueryEventTypesCodeFixGuardTests
{
    [Fact]
    public async Task RegisterCodeFixes_SpanOutsideTypeDeclaration_DoesNothing()
    {
        const string source = """
            namespace Sample;

            public sealed class Plain;
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var root = await document.GetSyntaxRootAsync(TestContext.Current.CancellationToken)
            ?? throw new InvalidOperationException("Syntax root was not created.");
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.MissingProjectorQueryEventTypesId,
            root.GetFirstToken().Span);
        var actions = await GetActionsAsync(document, diagnostic);

        Assert.Empty(actions);
    }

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

        await new MissingProjectorQueryEventTypesCodeFixProvider().RegisterCodeFixesAsync(codeFixContext);

        return actions;
    }
}
