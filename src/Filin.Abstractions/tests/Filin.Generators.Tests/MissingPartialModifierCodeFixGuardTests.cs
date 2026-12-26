using System.Collections.Immutable;

using Filin.CodeFixes;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Filin.Generators.Tests;

public sealed class MissingPartialModifierCodeFixGuardTests
{
    [Fact]
    public async Task AddPartialModifierAsync_WhenDeclarationIsAlreadyPartial_ReturnsSameDocument()
    {
        const string source = """
            using Filin;

            namespace Sample;

            public sealed partial class AlreadyPartial
            {
                public static ProjectorId ProjectorId => new("query");
                public static bool InMemoryOnly => false;
            }
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var root = await document.GetSyntaxRootAsync(TestContext.Current.CancellationToken)
            ?? throw new InvalidOperationException("Syntax root was not created.");
        var declaration = root.DescendantNodes().OfType<TypeDeclarationSyntax>().Single();
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.MissingPartialModifierId,
            declaration.Span);
        var actions = await GetActionsAsync(document, diagnostic);
        var action = Assert.Single(actions);
        Assert.Equal(MissingPartialModifierCodeFixProvider.AddPartialModifierEquivalenceKey, action.EquivalenceKey);

        var operations = await action.GetOperationsAsync(TestContext.Current.CancellationToken);
        var changedSolution = operations.OfType<ApplyChangesOperation>().Single().ChangedSolution;
        var changedDocument = changedSolution.GetDocument(document.Id)
            ?? throw new InvalidOperationException("Fixed document was not found.");
        var originalText = (await document.GetTextAsync(TestContext.Current.CancellationToken)).ToString();
        var changedText = (await changedDocument.GetTextAsync(TestContext.Current.CancellationToken)).ToString();

        Assert.Equal(originalText, changedText);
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

        await new MissingPartialModifierCodeFixProvider().RegisterCodeFixesAsync(codeFixContext);

        return actions;
    }
}
