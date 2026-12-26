using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Filin.Generators;

/// <summary>
/// Shared syntax helpers for locating event type expressions in <c>[QueryEventTypes]</c> attributes.
/// </summary>
static class QueryEventTypesSyntax
{
    internal static IParameterSymbol? GetParameter(IMethodSymbol constructor, int argumentIndex, AttributeArgumentSyntax argument)
    {
        if (argument.NameColon is not null)
        {
            var name = argument.NameColon.Name.Identifier.ValueText;

            foreach (var parameter in constructor.Parameters)
            {
                if (string.Equals(parameter.Name, name, StringComparison.Ordinal))
                {
                    return parameter;
                }
            }

            return null;
        }

        if (constructor.Parameters.IsDefaultOrEmpty)
        {
            return null;
        }

        var parameterIndex = Math.Min(argumentIndex, constructor.Parameters.Length - 1);

        return constructor.Parameters[parameterIndex];
    }

    internal static IEnumerable<ExpressionSyntax> GetEventTypeExpressions(ExpressionSyntax expression)
    {
        if (expression is ArrayCreationExpressionSyntax { Initializer: { } arrayInitializer })
        {
            return arrayInitializer.Expressions;
        }

        if (expression is ImplicitArrayCreationExpressionSyntax { Initializer: { } implicitArrayInitializer })
        {
            return implicitArrayInitializer.Expressions;
        }

        return [expression];
    }

    internal static bool HasEventTypeArguments(AttributeSyntax attribute, IMethodSymbol constructor)
    {
        if (attribute.ArgumentList is null)
        {
            return false;
        }

        for (var index = 0; index < attribute.ArgumentList.Arguments.Count; index++)
        {
            var argument = attribute.ArgumentList.Arguments[index];
            var parameter = GetParameter(constructor, index, argument);

            if (parameter is null || parameter.Type.SpecialType == SpecialType.System_Int32)
            {
                continue;
            }

            foreach (var _ in GetEventTypeExpressions(argument.Expression))
            {
                return true;
            }
        }

        return false;
    }
}
