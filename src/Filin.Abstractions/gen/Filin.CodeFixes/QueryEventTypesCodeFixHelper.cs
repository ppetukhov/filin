using Filin.Generators;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Formatting;

namespace Filin.CodeFixes;

/// <summary>
/// Shared syntax helpers for adding <c>[QueryEventTypes]</c> attributes.
/// </summary>
static class QueryEventTypesCodeFixHelper
{
    internal static string GetAttributeName(SemanticModel semanticModel, int position)
    {
        var attributeType = semanticModel.Compilation.GetTypeByMetadataName(Constants.QueryEventTypesAttribute);

        if (attributeType is null)
        {
            return "global::Filin.QueryEventTypes";
        }

        if (IsAttributeType(semanticModel, position, "QueryEventTypesAttribute", attributeType))
        {
            return "QueryEventTypes";
        }

        if (IsAttributeType(semanticModel, position, "Filin.QueryEventTypesAttribute", attributeType))
        {
            return "Filin.QueryEventTypes";
        }

        return "global::Filin.QueryEventTypes";
    }

    internal static SyntaxNode? AddAttribute(
        SyntaxNode root,
        TypeDeclarationSyntax declaration,
        int? queryId,
        string attributeName)
    {
        var attribute = SyntaxFactory.Attribute(SyntaxFactory.ParseName(attributeName));

        if (queryId is { } id)
        {
            var literal = SyntaxFactory.LiteralExpression(
                SyntaxKind.NumericLiteralExpression,
                SyntaxFactory.Literal(id));
            attribute = attribute.WithArgumentList(
                SyntaxFactory.AttributeArgumentList(
                    SyntaxFactory.SingletonSeparatedList(SyntaxFactory.AttributeArgument(literal))));
        }

        var attributeList = SyntaxFactory.AttributeList(
                SyntaxFactory.SingletonSeparatedList(attribute))
            .WithTrailingTrivia(SyntaxFactory.ElasticCarriageReturnLineFeed);
        var updatedDeclaration = declaration;

        if (declaration.AttributeLists.Count == 0)
        {
            attributeList = attributeList.WithLeadingTrivia(declaration.GetLeadingTrivia());
            updatedDeclaration = updatedDeclaration.WithLeadingTrivia();
        }

        updatedDeclaration = updatedDeclaration
            .AddAttributeLists(attributeList)
            .WithAdditionalAnnotations(Formatter.Annotation);

        return root.ReplaceNode(declaration, updatedDeclaration);
    }

    static bool IsAttributeType(
        SemanticModel semanticModel,
        int position,
        string typeName,
        INamedTypeSymbol attributeType)
    {
        var type = semanticModel.GetSpeculativeTypeInfo(
            position,
            SyntaxFactory.ParseTypeName(typeName),
            SpeculativeBindingOption.BindAsTypeOrNamespace).Type;

        return SymbolEqualityComparer.Default.Equals(type, attributeType);
    }
}
