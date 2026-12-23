using System.Collections.Immutable;
using System.Composition;

using Filin.Generators;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Filin.CodeFixes;

/// <summary>
/// Provides code fixes for <c>FILIN010</c> diagnostics.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(QueryTagParametersCodeFixProvider)), Shared]
public sealed class QueryTagParametersCodeFixProvider : CodeFixProvider
{
    internal const string RemoveQueryTagParameterEquivalenceKey = "RemoveQueryTagParameter";

    /// <inheritdoc/>
    public override ImmutableArray<string> FixableDiagnosticIds =>
        [DiagnosticDescriptors.UnmatchedQueryTagParameterId];

    /// <inheritdoc/>
    public override FixAllProvider GetFixAllProvider() => UnmatchedQueryTagFixAllProvider.QueryTagParameters;

    /// <inheritdoc/>
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);

        if (root is null || context.Diagnostics.IsDefaultOrEmpty)
        {
            return;
        }

        var targetExpression = AttributeValueCodeFixHelper.FindTargetExpression(root, context.Span);

        if (targetExpression is null ||
            targetExpression.FirstAncestorOrSelf<AttributeSyntax>() is not { } attribute ||
            attribute.Parent is not AttributeListSyntax { Parent: TypeDeclarationSyntax })
        {
            return;
        }

        var semanticModel = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);

        if (semanticModel is null ||
            semanticModel.Compilation.GetTypeByMetadataName(Constants.QueryTagParametersAttribute) is not { } queryTagParametersAttribute ||
            semanticModel.GetSymbolInfo(attribute, context.CancellationToken).Symbol is not IMethodSymbol constructor ||
            !SymbolEqualityComparer.Default.Equals(constructor.ContainingType, queryTagParametersAttribute))
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                Localization.RemoveQueryTagParameterTitle,
                cancellationToken => RemoveValueAsync(
                    context.Document,
                    targetExpression,
                    constructor,
                    cancellationToken),
                RemoveQueryTagParameterEquivalenceKey),
            context.Diagnostics[0]);
    }

    static async Task<Document> RemoveValueAsync(
        Document document,
        ExpressionSyntax targetExpression,
        IMethodSymbol constructor,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);

        if (root is null ||
            !AttributeValueCodeFixHelper.TryRemoveValueFromRoot(
                root,
                targetExpression,
                constructor,
                out var newRoot) ||
            newRoot is null)
        {
            return document;
        }

        return document.WithSyntaxRoot(newRoot);
    }
}
