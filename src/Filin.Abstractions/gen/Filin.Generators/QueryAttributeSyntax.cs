using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Filin.Generators;

/// <summary>
/// Shared syntax helpers for query attributes with a query identifier and string values.
/// </summary>
static class QueryAttributeSyntax
{
    internal static bool TryGetQueryId(
        AttributeSyntax attribute,
        IMethodSymbol constructor,
        SemanticModel semanticModel,
        CancellationToken cancellationToken,
        out int queryId) =>
        TryGetQueryIdArgument(attribute, constructor, semanticModel, cancellationToken, out _, out queryId);

    internal static bool TryGetQueryIdArgument(
        AttributeSyntax attribute,
        IMethodSymbol constructor,
        SemanticModel semanticModel,
        CancellationToken cancellationToken,
        out AttributeArgumentSyntax? queryIdArgument,
        out int queryId)
    {
        queryIdArgument = null;
        queryId = 0;

        if (attribute.ArgumentList is null)
        {
            return true;
        }

        var arguments = attribute.ArgumentList.Arguments;

        for (var index = 0; index < arguments.Count; index++)
        {
            var argument = arguments[index];

            if (argument.NameEquals is not null)
            {
                continue;
            }

            var parameter = QueryEventTypesSyntax.GetParameter(constructor, index, argument);

            if (parameter is null || parameter.Type.SpecialType != SpecialType.System_Int32)
            {
                continue;
            }

            var constantValue = semanticModel.GetConstantValue(argument.Expression, cancellationToken);

            if (!constantValue.HasValue || constantValue.Value is not int value)
            {
                return false;
            }

            queryIdArgument = argument;
            queryId = value;

            return true;
        }

        return true;
    }

    internal static IEnumerable<ExpressionSyntax> GetValueExpressions(
        AttributeSyntax attribute,
        IMethodSymbol constructor)
    {
        if (attribute.ArgumentList is null)
        {
            return [];
        }

        return GetValueExpressionsCore(attribute.ArgumentList.Arguments, constructor);
    }

    internal static bool HasValueArguments(AttributeSyntax attribute, IMethodSymbol constructor)
    {
        foreach (var _ in GetValueExpressions(attribute, constructor))
        {
            return true;
        }

        return false;
    }

    static IEnumerable<ExpressionSyntax> GetValueExpressionsCore(
        SeparatedSyntaxList<AttributeArgumentSyntax> arguments,
        IMethodSymbol constructor)
    {
        for (var index = 0; index < arguments.Count; index++)
        {
            var argument = arguments[index];

            if (argument.NameEquals is not null)
            {
                continue;
            }

            var parameter = QueryEventTypesSyntax.GetParameter(constructor, index, argument);

            if (parameter is null || parameter.Type.SpecialType == SpecialType.System_Int32)
            {
                continue;
            }

            foreach (var expression in QueryEventTypesSyntax.GetEventTypeExpressions(argument.Expression))
            {
                yield return expression;
            }
        }
    }
}
