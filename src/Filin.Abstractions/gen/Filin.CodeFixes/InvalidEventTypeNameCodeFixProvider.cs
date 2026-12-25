using System.Collections.Immutable;
using System.Composition;

using Filin.Generators;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Filin.CodeFixes;

/// <summary>
/// Provides code fixes for <c>FILIN302</c> diagnostics.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(InvalidEventTypeNameCodeFixProvider)), Shared]
public sealed class InvalidEventTypeNameCodeFixProvider : CodeFixProvider
{
    internal const string RemoveEventTypeAttributeEquivalenceKey = "RemoveEventTypeAttribute";

    /// <inheritdoc/>
    public override ImmutableArray<string> FixableDiagnosticIds =>
        [DiagnosticDescriptors.InvalidEventTypeNameId];

    /// <inheritdoc/>
    public override FixAllProvider GetFixAllProvider() => QueryEventTypesFixAllProvider.Instance;

    /// <inheritdoc/>
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);

        if (root is null || context.Diagnostics.IsDefaultOrEmpty)
        {
            return;
        }

        var diagnostic = context.Diagnostics[0];
        var targetExpression = QueryEventTypesCodeFixProvider.FindTargetExpression(root, context.Span);

        if (targetExpression is null ||
            targetExpression.FirstAncestorOrSelf<AttributeSyntax>() is not { } attribute ||
            attribute.Parent is not AttributeListSyntax { Parent: TypeDeclarationSyntax })
        {
            return;
        }

        var semanticModel = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);

        if (semanticModel is null ||
            semanticModel.GetSymbolInfo(attribute, context.CancellationToken).Symbol is not IMethodSymbol constructor)
        {
            return;
        }

        var compilation = semanticModel.Compilation;
        var eventTypeAttribute = compilation.GetTypeByMetadataName(Constants.EventTypeAttribute);
        var queryEventTypesAttribute = compilation.GetTypeByMetadataName(Constants.QueryEventTypesAttribute);

        if (SymbolEqualityComparer.Default.Equals(constructor.ContainingType, queryEventTypesAttribute))
        {
            RegisterQueryEventTypesCodeFixes(
                context,
                semanticModel,
                compilation,
                eventTypeAttribute,
                targetExpression,
                constructor,
                diagnostic);

            return;
        }

        if (SymbolEqualityComparer.Default.Equals(constructor.ContainingType, eventTypeAttribute))
        {
            RegisterEventTypeDeclarationCodeFixes(
                context,
                semanticModel,
                targetExpression,
                diagnostic);
        }
    }

    static void RegisterQueryEventTypesCodeFixes(
        CodeFixContext context,
        SemanticModel semanticModel,
        Compilation compilation,
        INamedTypeSymbol? eventTypeAttribute,
        ExpressionSyntax targetExpression,
        IMethodSymbol constructor,
        Diagnostic diagnostic)
    {
        context.RegisterCodeFix(
            CodeAction.Create(
                Localization.RemoveQueryEventTypeTitle,
                cancellationToken => RemoveQueryEventTypeAsync(
                    context.Document,
                    targetExpression,
                    constructor,
                    cancellationToken),
                QueryEventTypesCodeFixProvider.RemoveQueryEventTypeEquivalenceKey),
            diagnostic);

        var constantValue = semanticModel.GetConstantValue(targetExpression, context.CancellationToken);

        if (!constantValue.HasValue ||
            eventTypeAttribute is null)
        {
            return;
        }

        var replacement = EventTypeNameValidation.RemoveWhitespace(constantValue.Value as string);

        if (replacement.Length == 0)
        {
            return;
        }

        var catalog = EventTypeCatalog.Create(compilation, eventTypeAttribute);

        if (!catalog.Contains(replacement))
        {
            return;
        }

        RegisterReplacement(context, targetExpression, replacement, diagnostic);
    }

    static void RegisterEventTypeDeclarationCodeFixes(
        CodeFixContext context,
        SemanticModel semanticModel,
        ExpressionSyntax targetExpression,
        Diagnostic diagnostic)
    {
        context.RegisterCodeFix(
            CodeAction.Create(
                Localization.RemoveEventTypeAttributeTitle,
                cancellationToken => RemoveAttributeAsync(context.Document, targetExpression, cancellationToken),
                RemoveEventTypeAttributeEquivalenceKey),
            diagnostic);

        var constantValue = semanticModel.GetConstantValue(targetExpression, context.CancellationToken);

        if (!constantValue.HasValue)
        {
            return;
        }

        var replacement = EventTypeNameValidation.RemoveWhitespace(constantValue.Value as string);

        if (replacement.Length > 0)
        {
            RegisterReplacement(context, targetExpression, replacement, diagnostic);
        }
    }

    static void RegisterReplacement(
        CodeFixContext context,
        ExpressionSyntax targetExpression,
        string replacement,
        Diagnostic diagnostic)
    {
        context.RegisterCodeFix(
            CodeAction.Create(
                Localization.GetReplaceQueryEventTypeTitle(replacement),
                cancellationToken => QueryEventTypesCodeFixProvider.ReplaceEventTypeAsync(
                    context.Document,
                    targetExpression,
                    replacement,
                    cancellationToken),
                QueryEventTypesCodeFixProvider.ReplaceQueryEventTypeEquivalenceKeyPrefix + replacement),
            diagnostic);
    }

    static async Task<Document> RemoveQueryEventTypeAsync(
        Document document,
        ExpressionSyntax targetExpression,
        IMethodSymbol constructor,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);

        if (root is null ||
            !QueryEventTypesCodeFixProvider.TryRemoveEventTypeFromRoot(root, targetExpression, constructor, out var newRoot) ||
            newRoot is null)
        {
            return document;
        }

        return document.WithSyntaxRoot(newRoot);
    }

    static async Task<Document> RemoveAttributeAsync(
        Document document,
        ExpressionSyntax targetExpression,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);

        if (root is null ||
            targetExpression.FirstAncestorOrSelf<AttributeSyntax>() is not { } attribute ||
            !QueryEventTypesCodeFixProvider.TryRemoveAttributeFromRoot(root, attribute, out var newRoot) ||
            newRoot is null)
        {
            return document;
        }

        return document.WithSyntaxRoot(newRoot);
    }
}
