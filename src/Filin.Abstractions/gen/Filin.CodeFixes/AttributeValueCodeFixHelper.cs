using Filin.Generators;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Formatting;
using Microsoft.CodeAnalysis.Text;

namespace Filin.CodeFixes;

/// <summary>
/// Shared syntax operations for removing string values from query attributes.
/// </summary>
static class AttributeValueCodeFixHelper
{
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

    internal static bool TryRemoveValueFromRoot(
        SyntaxNode root,
        ExpressionSyntax targetExpression,
        IMethodSymbol constructor,
        out SyntaxNode? newRoot)
    {
        newRoot = null;

        if (targetExpression.FirstAncestorOrSelf<AttributeSyntax>() is not { } attribute ||
            !TryRemoveValue(attribute, targetExpression, constructor, out var updatedAttribute))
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

        if (attribute.Parent is not AttributeListSyntax attributeList)
        {
            return false;
        }

        if (attributeList.Parent is MemberDeclarationSyntax declaration)
        {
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

        if (attributeList.Parent is not ParameterSyntax parameter)
        {
            return false;
        }

        if (attributeList.Attributes.Count == 1)
        {
            var updatedParameter = parameter.WithAttributeLists(parameter.AttributeLists.Remove(attributeList));

            if (parameter.AttributeLists.Count > 0 && parameter.AttributeLists[0] == attributeList)
            {
                updatedParameter = updatedParameter.WithLeadingTrivia(attributeList.GetLeadingTrivia());
            }

            updatedParameter = updatedParameter.WithAdditionalAnnotations(Formatter.Annotation);
            newRoot = root.ReplaceNode(parameter, updatedParameter);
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

    static bool TryRemoveValue(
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
                updatedAttribute = QueryAttributeSyntax.HasValueArguments(updated, constructor)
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
            updatedAttribute = QueryAttributeSyntax.HasValueArguments(updatedAttr, constructor)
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
