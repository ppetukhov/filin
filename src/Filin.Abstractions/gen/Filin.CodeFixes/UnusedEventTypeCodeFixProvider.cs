using System.Collections.Immutable;
using System.Composition;

using Filin.Generators;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Filin.CodeFixes;

/// <summary>
/// Provides code fixes for <c>FILIN303</c> diagnostics.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(UnusedEventTypeCodeFixProvider)), Shared]
public sealed class UnusedEventTypeCodeFixProvider : CodeFixProvider
{
    internal const string RemoveUnusedEventTypeAttributeEquivalenceKey = "RemoveUnusedEventTypeAttribute";

    /// <inheritdoc/>
    public override ImmutableArray<string> FixableDiagnosticIds =>
        [DiagnosticDescriptors.UnusedEventTypeId];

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
        var attribute = FindAttribute(root, context.Span);

        if (attribute is null || attribute.Parent is not AttributeListSyntax { Parent: TypeDeclarationSyntax })
        {
            return;
        }

        var semanticModel = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);

        if (semanticModel is null ||
            semanticModel.Compilation.GetTypeByMetadataName(Constants.EventTypeAttribute) is not { } eventTypeAttribute ||
            semanticModel.GetSymbolInfo(attribute, context.CancellationToken).Symbol is not IMethodSymbol constructor ||
            !SymbolEqualityComparer.Default.Equals(constructor.ContainingType, eventTypeAttribute))
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                Localization.RemoveEventTypeAttributeTitle,
                cancellationToken => RemoveAttributeAsync(context.Document, context.Span, cancellationToken),
                RemoveUnusedEventTypeAttributeEquivalenceKey),
            diagnostic);
    }

    static AttributeSyntax? FindAttribute(SyntaxNode root, TextSpan span)
    {
        var node = root.FindNode(span, getInnermostNodeForTie: true);

        if (node.FirstAncestorOrSelf<AttributeSyntax>() is { } attribute)
        {
            return attribute;
        }

        return root.FindToken(span.Start).Parent?.FirstAncestorOrSelf<AttributeSyntax>();
    }

    static async Task<Document> RemoveAttributeAsync(Document document, TextSpan span, CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);

        if (root is null ||
            FindAttribute(root, span) is not { } attribute ||
            !QueryEventTypesCodeFixProvider.TryRemoveAttributeFromRoot(root, attribute, out var newRoot) ||
            newRoot is null)
        {
            return document;
        }

        return document.WithSyntaxRoot(newRoot);
    }
}
