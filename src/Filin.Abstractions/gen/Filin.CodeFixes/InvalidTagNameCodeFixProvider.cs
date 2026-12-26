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
/// Identifies the attribute location that declares an invalid tag name.
/// </summary>
internal enum InvalidTagTargetKind
{
    EventTag,
    QueryTags,
    QueryTagParameters,
    From,
}

/// <summary>
/// Provides code fixes for <c>FILIN502</c> diagnostics.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(InvalidTagNameCodeFixProvider)), Shared]
public sealed class InvalidTagNameCodeFixProvider : CodeFixProvider
{
    internal const string ReplaceInvalidTagEquivalenceKey = "ReplaceInvalidTag";
    internal const string RemoveInvalidEventTagEquivalenceKey = "RemoveInvalidEventTag";
    internal const string RemoveInvalidQueryTagEquivalenceKey = "RemoveInvalidQueryTag";
    internal const string RemoveInvalidQueryTagParameterEquivalenceKey = "RemoveInvalidQueryTagParameter";
    internal const string RemoveInvalidTagFromEquivalenceKey = "RemoveInvalidTagFrom";

    /// <inheritdoc/>
    public override ImmutableArray<string> FixableDiagnosticIds =>
        [DiagnosticDescriptors.InvalidTagNameId];

    /// <inheritdoc/>
    public override FixAllProvider GetFixAllProvider() => InvalidTagNameFixAllProvider.Instance;

    /// <inheritdoc/>
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);

        if (root is null || context.Diagnostics.IsDefaultOrEmpty)
        {
            return;
        }

        var diagnostic = context.Diagnostics[0];
        var targetExpression = AttributeValueCodeFixHelper.FindTargetExpression(root, context.Span);

        if (targetExpression is null)
        {
            return;
        }

        var semanticModel = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);

        if (semanticModel is null ||
            !TryGetTargetKind(
                semanticModel,
                targetExpression,
                context.CancellationToken,
                out var kind,
                out _))
        {
            return;
        }

        RegisterRemoveCodeFix(context, targetExpression, kind, diagnostic);

        var constantValue = semanticModel.GetConstantValue(targetExpression, context.CancellationToken);

        if (!constantValue.HasValue ||
            constantValue.Value is not string rawValue)
        {
            return;
        }

        var sanitized = TagNameValidation.SanitizeTagName(rawValue);

        if (!TagNameValidation.IsValidTagName(sanitized) ||
            string.Equals(sanitized, rawValue, StringComparison.Ordinal))
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                Localization.GetReplaceInvalidTagTitle(sanitized),
                cancellationToken => ReplaceTagAsync(
                    context.Document,
                    targetExpression,
                    sanitized,
                    cancellationToken),
                ReplaceInvalidTagEquivalenceKey),
            diagnostic);
    }

    static void RegisterRemoveCodeFix(
        CodeFixContext context,
        ExpressionSyntax targetExpression,
        InvalidTagTargetKind kind,
        Diagnostic diagnostic)
    {
        var (title, equivalenceKey) = GetRemoveAction(kind);

        context.RegisterCodeFix(
            CodeAction.Create(
                title,
                cancellationToken => RemoveTagAsync(
                    context.Document,
                    targetExpression,
                    kind,
                    cancellationToken),
                equivalenceKey),
            diagnostic);
    }

    static (string Title, string EquivalenceKey) GetRemoveAction(InvalidTagTargetKind kind)
    {
        if (kind == InvalidTagTargetKind.EventTag)
        {
            return (Localization.RemoveInvalidEventTagTitle, RemoveInvalidEventTagEquivalenceKey);
        }

        if (kind == InvalidTagTargetKind.QueryTags)
        {
            return (Localization.RemoveInvalidQueryTagTitle, RemoveInvalidQueryTagEquivalenceKey);
        }

        if (kind == InvalidTagTargetKind.QueryTagParameters)
        {
            return (Localization.RemoveInvalidQueryTagParameterTitle, RemoveInvalidQueryTagParameterEquivalenceKey);
        }

        return (Localization.RemoveInvalidTagFromTitle, RemoveInvalidTagFromEquivalenceKey);
    }

    internal static bool TryGetTargetKind(
        SemanticModel semanticModel,
        ExpressionSyntax targetExpression,
        CancellationToken cancellationToken,
        out InvalidTagTargetKind kind,
        out IMethodSymbol? constructor)
    {
        kind = default;
        constructor = null;

        if (targetExpression.FirstAncestorOrSelf<AttributeSyntax>() is not { } attribute ||
            semanticModel.GetSymbolInfo(attribute, cancellationToken).Symbol is not IMethodSymbol method)
        {
            return false;
        }

        var compilation = semanticModel.Compilation;
        var attributeType = method.ContainingType;

        if (compilation.GetTypeByMetadataName(Constants.EventTagAttribute) is { } eventTagAttribute &&
            SymbolEqualityComparer.Default.Equals(attributeType, eventTagAttribute))
        {
            kind = InvalidTagTargetKind.EventTag;
            constructor = method;

            return true;
        }

        if (compilation.GetTypeByMetadataName(Constants.QueryTagsAttribute) is { } queryTagsAttribute &&
            SymbolEqualityComparer.Default.Equals(attributeType, queryTagsAttribute))
        {
            kind = InvalidTagTargetKind.QueryTags;
            constructor = method;

            return true;
        }

        if (compilation.GetTypeByMetadataName(Constants.QueryTagParametersAttribute) is { } queryTagParametersAttribute &&
            SymbolEqualityComparer.Default.Equals(attributeType, queryTagParametersAttribute))
        {
            kind = IsFromArgument(attribute, targetExpression)
                ? InvalidTagTargetKind.From
                : InvalidTagTargetKind.QueryTagParameters;
            constructor = method;

            return true;
        }

        return false;
    }

    static bool IsFromArgument(AttributeSyntax attribute, ExpressionSyntax targetExpression)
    {
        if (attribute.ArgumentList is null)
        {
            return false;
        }

        foreach (var argument in attribute.ArgumentList.Arguments)
        {
            if (argument.Expression == targetExpression)
            {
                return argument.NameEquals is not null &&
                    string.Equals(argument.NameEquals.Name.Identifier.ValueText, "From", StringComparison.Ordinal);
            }
        }

        return false;
    }

    internal static async Task<Document> ReplaceTagAsync(
        Document document,
        ExpressionSyntax targetExpression,
        string replacement,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);

        if (root is null)
        {
            return document;
        }

        var newRoot = ReplaceTagInRoot(root, targetExpression, replacement);

        return document.WithSyntaxRoot(newRoot);
    }

    internal static SyntaxNode ReplaceTagInRoot(
        SyntaxNode root,
        ExpressionSyntax targetExpression,
        string replacement)
    {
        var literalExpression = SyntaxFactory
            .LiteralExpression(SyntaxKind.StringLiteralExpression, SyntaxFactory.Literal(replacement))
            .WithTriviaFrom(targetExpression)
            .WithAdditionalAnnotations(Formatter.Annotation);

        return root.ReplaceNode(targetExpression, literalExpression);
    }

    internal static async Task<Document> RemoveTagAsync(
        Document document,
        ExpressionSyntax targetExpression,
        InvalidTagTargetKind kind,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);

        if (root is null ||
            semanticModel is null ||
            targetExpression.FirstAncestorOrSelf<AttributeSyntax>() is not { } attribute ||
            semanticModel.GetSymbolInfo(attribute, cancellationToken).Symbol is not IMethodSymbol constructor ||
            !TryRemoveTagInRoot(root, targetExpression, kind, constructor, out var newRoot) ||
            newRoot is null)
        {
            return document;
        }

        return document.WithSyntaxRoot(newRoot);
    }

    internal static bool TryRemoveTagInRoot(
        SyntaxNode root,
        ExpressionSyntax targetExpression,
        InvalidTagTargetKind kind,
        IMethodSymbol constructor,
        out SyntaxNode? newRoot)
    {
        newRoot = null;

        if (kind == InvalidTagTargetKind.EventTag)
        {
            if (targetExpression.FirstAncestorOrSelf<AttributeSyntax>() is not { } attribute)
            {
                return false;
            }

            return AttributeValueCodeFixHelper.TryRemoveAttributeFromRoot(root, attribute, out newRoot);
        }

        if (kind == InvalidTagTargetKind.From)
        {
            return TryRemoveFromArgument(root, targetExpression, out newRoot);
        }

        return AttributeValueCodeFixHelper.TryRemoveValueFromRoot(
            root,
            targetExpression,
            constructor,
            out newRoot);
    }

    internal static bool TryRemoveFromArgument(
        SyntaxNode root,
        ExpressionSyntax targetExpression,
        out SyntaxNode? newRoot)
    {
        newRoot = null;

        if (targetExpression.FirstAncestorOrSelf<AttributeSyntax>() is not { ArgumentList: { } argumentList } attribute)
        {
            return false;
        }

        for (var index = 0; index < argumentList.Arguments.Count; index++)
        {
            var argument = argumentList.Arguments[index];

            if (argument.Expression != targetExpression ||
                argument.NameEquals is null ||
                !string.Equals(argument.NameEquals.Name.Identifier.ValueText, "From", StringComparison.Ordinal))
            {
                continue;
            }

            var updatedAttribute = attribute
                .WithArgumentList(argumentList.WithArguments(argumentList.Arguments.Remove(argument)))
                .WithAdditionalAnnotations(Formatter.Annotation);
            newRoot = root.ReplaceNode(attribute, updatedAttribute);

            return true;
        }

        return false;
    }
}
