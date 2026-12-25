using System.Collections.Immutable;
using System.Composition;

using Filin.Generators;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Filin.CodeFixes;

/// <summary>
/// Provides code fixes for <c>FILIN404</c> diagnostics.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(MissingProjectorQueryEventTypesCodeFixProvider)), Shared]
public sealed class MissingProjectorQueryEventTypesCodeFixProvider : CodeFixProvider
{
    internal const string AddQueryEventTypesEquivalenceKey = "AddProjectorQueryEventTypes";

    /// <inheritdoc/>
    public override ImmutableArray<string> FixableDiagnosticIds =>
        [DiagnosticDescriptors.MissingProjectorQueryEventTypesId];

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

        if (root.FindNode(context.Span, getInnermostNodeForTie: true)
                .FirstAncestorOrSelf<TypeDeclarationSyntax>() is not { } declaration)
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                Localization.AddProjectorQueryEventTypesTitle,
                cancellationToken => AddQueryEventTypesAsync(context.Document, declaration, cancellationToken),
                AddQueryEventTypesEquivalenceKey),
            context.Diagnostics[0]);
    }

    static async Task<Document> AddQueryEventTypesAsync(
        Document document,
        TypeDeclarationSyntax declaration,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);

        if (root is null || semanticModel is null)
        {
            return document;
        }

        var attributeName = QueryEventTypesCodeFixHelper.GetAttributeName(semanticModel, declaration.SpanStart);
        var newRoot = QueryEventTypesCodeFixHelper.AddAttribute(root, declaration, queryId: null, attributeName);

        return newRoot is null ? document : document.WithSyntaxRoot(newRoot);
    }
}
