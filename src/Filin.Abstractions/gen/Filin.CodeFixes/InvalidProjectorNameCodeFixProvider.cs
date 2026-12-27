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
/// Provides code fixes for <c>FILIN205</c> diagnostics.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(InvalidProjectorNameCodeFixProvider)), Shared]
public sealed class InvalidProjectorNameCodeFixProvider : CodeFixProvider
{
    internal const string ReplaceInvalidProjectorNameEquivalenceKey = "ReplaceInvalidProjectorName";
    internal const string RemoveProjectorAttributeEquivalenceKey = "RemoveInvalidProjectorAttribute";
    internal const string MoveProjectorVersionToArgumentEquivalenceKey = "MoveProjectorVersionToArgument";

    /// <inheritdoc/>
    public override ImmutableArray<string> FixableDiagnosticIds =>
        [DiagnosticDescriptors.InvalidProjectorNameId];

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
        var targetExpression = AttributeValueCodeFixHelper.FindTargetExpression(root, context.Span);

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

        var projectorAttribute = semanticModel.Compilation.GetTypeByMetadataName(Constants.ProjectorAttribute);
        var chainedProjectorAttribute = semanticModel.Compilation.GetTypeByMetadataName(Constants.ChainedProjectorAttribute);
        var isProjectorAttribute = projectorAttribute is not null &&
            SymbolEqualityComparer.Default.Equals(constructor.ContainingType, projectorAttribute);
        var isChainedProjectorAttribute = chainedProjectorAttribute is not null &&
            SymbolEqualityComparer.Default.Equals(constructor.ContainingType, chainedProjectorAttribute);

        if (!isProjectorAttribute && !isChainedProjectorAttribute)
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                isChainedProjectorAttribute
                    ? Localization.RemoveInvalidChainedProjectorAttributeTitle
                    : Localization.RemoveInvalidProjectorAttributeTitle,
                cancellationToken => RemoveAttributeAsync(context.Document, targetExpression, cancellationToken),
                RemoveProjectorAttributeEquivalenceKey),
            diagnostic);

        var constantValue = semanticModel.GetConstantValue(targetExpression, context.CancellationToken);

        if (!constantValue.HasValue)
        {
            return;
        }

        var versionSpecified = HasVersionArgument(attribute, constructor);
        var sanitized = ProjectorNameValidation.SanitizeProjectorName(constantValue.Value as string);

        if (!versionSpecified &&
            EventTypeNameValidation.TryParseVersionSuffix(sanitized, out var baseName, out _, out var version) &&
            EventTypeNameValidation.IsValidName(baseName))
        {
            context.RegisterCodeFix(
                CodeAction.Create(
                    isChainedProjectorAttribute
                        ? Localization.MoveProjectorVersionToChainedArgumentTitle
                        : Localization.MoveProjectorVersionToArgumentTitle,
                    cancellationToken => MoveVersionToArgumentAsync(
                        context.Document,
                        targetExpression,
                        baseName,
                        version,
                        cancellationToken),
                    MoveProjectorVersionToArgumentEquivalenceKey),
                diagnostic);
        }

        if (!ProjectorNameValidation.IsValidProjectorName(sanitized, versionSpecified) ||
            string.Equals(sanitized, constantValue.Value as string, StringComparison.Ordinal))
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                Localization.GetReplaceInvalidProjectorNameTitle(sanitized),
                cancellationToken => ReplaceNameAsync(
                    context.Document,
                    targetExpression,
                    sanitized,
                    cancellationToken),
                ReplaceInvalidProjectorNameEquivalenceKey),
            diagnostic);
    }

    static bool HasVersionArgument(AttributeSyntax attribute, IMethodSymbol constructor)
    {
        if (attribute.ArgumentList is null)
        {
            return false;
        }

        for (var index = 0; index < attribute.ArgumentList.Arguments.Count; index++)
        {
            var argument = attribute.ArgumentList.Arguments[index];
            var parameter = QueryEventTypesSyntax.GetParameter(constructor, index, argument);

            if (parameter is not null && parameter.Type.SpecialType == SpecialType.System_UInt32)
            {
                return true;
            }
        }

        return false;
    }

    static async Task<Document> RemoveAttributeAsync(
        Document document,
        ExpressionSyntax targetExpression,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);

        if (root is null ||
            targetExpression.FirstAncestorOrSelf<AttributeSyntax>() is not { } attribute ||
            !AttributeValueCodeFixHelper.TryRemoveAttributeFromRoot(root, attribute, out var newRoot) ||
            newRoot is null)
        {
            return document;
        }

        return document.WithSyntaxRoot(newRoot);
    }

    static async Task<Document> ReplaceNameAsync(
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

        var replacementExpression = SyntaxFactory
            .LiteralExpression(SyntaxKind.StringLiteralExpression, SyntaxFactory.Literal(replacement))
            .WithTriviaFrom(targetExpression)
            .WithAdditionalAnnotations(Formatter.Annotation);
        var newRoot = root.ReplaceNode(targetExpression, replacementExpression);

        return document.WithSyntaxRoot(newRoot);
    }

    static async Task<Document> MoveVersionToArgumentAsync(
        Document document,
        ExpressionSyntax targetExpression,
        string baseName,
        uint version,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);

        if (root is null ||
            !InvalidEventTypeNameCodeFixProvider.TryMoveVersionToArgument(
                root,
                targetExpression,
                baseName,
                version,
                out var newRoot) ||
            newRoot is null)
        {
            return document;
        }

        return document.WithSyntaxRoot(newRoot);
    }
}
