using System.Collections.Immutable;
using System.Composition;

using Filin.Generators;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Formatting;
using Microsoft.CodeAnalysis.Text;

namespace Filin.CodeFixes;

/// <summary>
/// Provides code fixes for <c>FILIN006</c> diagnostics.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(QueryEventTypesCodeFixProvider)), Shared]
public sealed class QueryEventTypesCodeFixProvider : CodeFixProvider
{
    internal const string RemoveQueryEventTypeEquivalenceKey = "RemoveQueryEventType";
    internal const string ReplaceQueryEventTypeEquivalenceKeyPrefix = "ReplaceQueryEventType:";

    /// <inheritdoc/>
    public override ImmutableArray<string> FixableDiagnosticIds =>
        [DiagnosticDescriptors.UnknownQueryEventTypeId];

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
        var targetExpression = FindTargetExpression(root, context.Span);

        if (targetExpression is null ||
            targetExpression.FirstAncestorOrSelf<AttributeSyntax>() is not { } attribute ||
            attribute.Parent is not AttributeListSyntax { Parent: TypeDeclarationSyntax })
        {
            return;
        }

        var semanticModel = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);

        if (semanticModel is null ||
            semanticModel.Compilation.GetTypeByMetadataName(Constants.QueryEventTypesAttribute) is not { } queryEventTypesAttribute ||
            semanticModel.GetSymbolInfo(attribute, context.CancellationToken).Symbol is not IMethodSymbol constructor ||
            !SymbolEqualityComparer.Default.Equals(constructor.ContainingType, queryEventTypesAttribute))
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                Localization.RemoveQueryEventTypeTitle,
                cancellationToken => RemoveEventTypeAsync(
                    context.Document,
                    targetExpression,
                    constructor,
                    cancellationToken),
                RemoveQueryEventTypeEquivalenceKey),
            diagnostic);

        var constantValue = semanticModel.GetConstantValue(targetExpression, context.CancellationToken);

        if (!constantValue.HasValue ||
            constantValue.Value is not string rawEventType ||
            semanticModel.Compilation.GetTypeByMetadataName(Constants.EventTypeAttribute) is not { } eventTypeAttribute)
        {
            return;
        }

        var eventType = rawEventType.Trim();

        if (eventType.Length == 0)
        {
            return;
        }

        var catalog = EventTypeCatalog.Create(semanticModel.Compilation, eventTypeAttribute);
        var replacements = new List<string>();

        foreach (var candidate in catalog.FindVersions(eventType))
        {
            AddReplacement(replacements, candidate);
        }

        foreach (var candidate in catalog.FindSimilar(eventType))
        {
            AddReplacement(replacements, candidate);
        }

        foreach (var replacement in replacements)
        {
            context.RegisterCodeFix(
                CodeAction.Create(
                    Localization.GetReplaceQueryEventTypeTitle(replacement),
                    cancellationToken => ReplaceEventTypeAsync(context.Document, targetExpression, replacement, cancellationToken),
                    ReplaceQueryEventTypeEquivalenceKeyPrefix + replacement),
                diagnostic);
        }
    }

    internal static ExpressionSyntax? FindTargetExpression(SyntaxNode root, TextSpan span)
    {
        var node = root.FindNode(span, getInnermostNodeForTie: true);

        if (node is ExpressionSyntax expression)
        {
            return expression;
        }

        var token = root.FindToken(span.Start);

        return token.Parent?.FirstAncestorOrSelf<ExpressionSyntax>();
    }

    static void AddReplacement(List<string> replacements, string candidate)
    {
        if (!replacements.Contains(candidate, StringComparer.Ordinal))
        {
            replacements.Add(candidate);
        }
    }

    internal static async Task<Document> ReplaceEventTypeAsync(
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

        var literalExpression = SyntaxFactory
            .LiteralExpression(SyntaxKind.StringLiteralExpression, SyntaxFactory.Literal(replacement))
            .WithTriviaFrom(targetExpression)
            .WithAdditionalAnnotations(Formatter.Annotation);
        var newRoot = root.ReplaceNode(targetExpression, literalExpression);

        return document.WithSyntaxRoot(newRoot);
    }

    static async Task<Document> RemoveEventTypeAsync(
        Document document,
        ExpressionSyntax targetExpression,
        IMethodSymbol constructor,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);

        if (root is null || !TryRemoveEventTypeFromRoot(root, targetExpression, constructor, out var newRoot) || newRoot is null)
        {
            return document;
        }

        return document.WithSyntaxRoot(newRoot);
    }

    internal static bool TryRemoveEventTypeFromRoot(
        SyntaxNode root,
        ExpressionSyntax targetExpression,
        IMethodSymbol constructor,
        out SyntaxNode? newRoot)
    {
        newRoot = null;

        if (targetExpression.FirstAncestorOrSelf<AttributeSyntax>() is not { } attribute ||
            !TryRemoveEventType(attribute, targetExpression, constructor, out var updatedAttribute))
        {
            return false;
        }

        if (updatedAttribute is null)
        {
            return TryRemoveAttributeFromRoot(root, attribute, out newRoot);
        }

        newRoot = root.ReplaceNode(attribute, updatedAttribute);

        return true;
    }

    internal static bool TryRemoveAttributeFromRoot(
        SyntaxNode root,
        AttributeSyntax attribute,
        out SyntaxNode? newRoot)
    {
        newRoot = null;

        if (attribute.Parent is not AttributeListSyntax attributeList ||
            attributeList.Parent is not TypeDeclarationSyntax declaration)
        {
            return false;
        }

        if (attributeList.Attributes.Count == 1)
        {
            var updatedDeclaration = declaration.WithAttributeLists(declaration.AttributeLists.Remove(attributeList));

            if (declaration.AttributeLists.Count > 0 && declaration.AttributeLists[0] == attributeList)
            {
                updatedDeclaration = updatedDeclaration.WithLeadingTrivia(attributeList.GetLeadingTrivia());
            }

            updatedDeclaration = updatedDeclaration.WithAdditionalAnnotations(Formatter.Annotation);
            newRoot = root.ReplaceNode(declaration, updatedDeclaration);
        }
        else
        {
            var updatedList = attributeList
                .WithAttributes(attributeList.Attributes.Remove(attribute))
                .WithAdditionalAnnotations(Formatter.Annotation);
            newRoot = root.ReplaceNode(attributeList, updatedList);
        }

        return true;
    }

    static bool TryRemoveEventType(
        AttributeSyntax attribute,
        ExpressionSyntax targetExpression,
        IMethodSymbol constructor,
        out AttributeSyntax? updatedAttribute)
    {
        updatedAttribute = attribute;

        if (attribute.ArgumentList is null)
        {
            return false;
        }

        var arguments = attribute.ArgumentList.Arguments;

        for (var index = 0; index < arguments.Count; index++)
        {
            var argument = arguments[index];

            if (argument.Expression == targetExpression)
            {
                var updatedArguments = arguments.Remove(argument);
                var updated = attribute.WithArgumentList(attribute.ArgumentList.WithArguments(updatedArguments));
                updatedAttribute = QueryEventTypesSyntax.HasEventTypeArguments(updated, constructor)
                    ? updated.WithAdditionalAnnotations(Formatter.Annotation)
                    : null;

                return true;
            }

            if (!TryRemoveArrayElement(argument.Expression, targetExpression, out var updatedArray, out var becameEmpty))
            {
                continue;
            }

            var updatedArgumentList = attribute.ArgumentList;

            if (becameEmpty || updatedArray is null)
            {
                updatedArgumentList = updatedArgumentList.WithArguments(arguments.Remove(argument));
            }
            else
            {
                var updatedArgument = argument.WithExpression(updatedArray);
                updatedArgumentList = updatedArgumentList.WithArguments(arguments.Replace(argument, updatedArgument));
            }

            var updatedAttr = attribute.WithArgumentList(updatedArgumentList);
            updatedAttribute = QueryEventTypesSyntax.HasEventTypeArguments(updatedAttr, constructor)
                ? updatedAttr.WithAdditionalAnnotations(Formatter.Annotation)
                : null;

            return true;
        }

        return false;
    }

    static bool TryRemoveArrayElement(
        ExpressionSyntax arrayExpression,
        ExpressionSyntax targetExpression,
        out ExpressionSyntax? updatedArray,
        out bool becameEmpty)
    {
        updatedArray = null;
        becameEmpty = false;

        InitializerExpressionSyntax? initializer;
        ArrayCreationExpressionSyntax? arrayCreation = null;
        ImplicitArrayCreationExpressionSyntax? implicitArrayCreation = null;

        if (arrayExpression is ArrayCreationExpressionSyntax explicitArray)
        {
            arrayCreation = explicitArray;
            initializer = explicitArray.Initializer;
        }
        else if (arrayExpression is ImplicitArrayCreationExpressionSyntax implicitArray)
        {
            implicitArrayCreation = implicitArray;
            initializer = implicitArray.Initializer;
        }
        else
        {
            return false;
        }

        if (initializer is null || !initializer.Expressions.Contains(targetExpression))
        {
            return false;
        }

        var updatedInitializer = initializer.WithExpressions(initializer.Expressions.Remove(targetExpression));

        if (updatedInitializer.Expressions.Count == 0)
        {
            becameEmpty = true;
            return true;
        }

        updatedArray = arrayCreation is not null
            ? arrayCreation.WithInitializer(updatedInitializer)
            : implicitArrayCreation!.WithInitializer(updatedInitializer);

        return true;
    }
}
