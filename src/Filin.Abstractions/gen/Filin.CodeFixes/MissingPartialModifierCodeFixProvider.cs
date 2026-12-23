using System.Collections.Immutable;
using System.Composition;

using Filin.Generators;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Formatting;

namespace Filin.CodeFixes;

/// <summary>
/// Provides a code fix for <c>FILIN001</c> diagnostics.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(MissingPartialModifierCodeFixProvider)), Shared]
public sealed class MissingPartialModifierCodeFixProvider : CodeFixProvider
{
    internal const string AddPartialModifierEquivalenceKey = "AddPartialModifier";

    /// <inheritdoc/>
    public override ImmutableArray<string> FixableDiagnosticIds =>
        [DiagnosticDescriptors.MissingPartialModifierId];

    /// <inheritdoc/>
    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    /// <inheritdoc/>
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);

        if (root is null || context.Diagnostics.IsDefaultOrEmpty)
        {
            return;
        }

        var diagnostic = context.Diagnostics[0];

        if (root.FindNode(context.Span, getInnermostNodeForTie: true) is not TypeDeclarationSyntax declaration)
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                Localization.AddPartialModifierTitle,
                cancellationToken => AddPartialModifierAsync(context.Document, declaration, cancellationToken),
                AddPartialModifierEquivalenceKey),
            diagnostic);
    }

    static async Task<Document> AddPartialModifierAsync(
        Document document,
        TypeDeclarationSyntax declaration,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);

        if (root is null)
        {
            return document;
        }

        var declarationsToUpdate = new HashSet<TypeDeclarationSyntax>();

        for (SyntaxNode? current = declaration; current is not null; current = current.Parent)
        {
            if (current is TypeDeclarationSyntax typeDeclaration &&
                !typeDeclaration.Modifiers.Any(SyntaxKind.PartialKeyword))
            {
                declarationsToUpdate.Add(typeDeclaration);
            }
        }

        if (declarationsToUpdate.Count == 0)
        {
            return document;
        }

        var newRoot = root.ReplaceNodes(
            declarationsToUpdate,
            static (_, rewritten) => AddPartialModifier(rewritten));

        return document.WithSyntaxRoot(newRoot);
    }

    static TypeDeclarationSyntax AddPartialModifier(TypeDeclarationSyntax declaration) =>
        declaration
            .AddModifiers(SyntaxFactory.Token(SyntaxKind.PartialKeyword).WithTrailingTrivia(SyntaxFactory.Space))
            .WithAdditionalAnnotations(Formatter.Annotation);
}
