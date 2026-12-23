using System.Collections.Immutable;

using Microsoft.CodeAnalysis;

namespace Filin.Generators;

/// <summary>
/// Resolves the event type names selected by <c>[QueryEventTypes]</c> for a specific query identifier.
/// </summary>
readonly record struct QueryEventTypeSelection(ImmutableArray<string> Names, bool HasInvalidNames)
{
    internal static QueryEventTypeSelection Get(
        INamedTypeSymbol targetType,
        INamedTypeSymbol queryEventTypesAttribute,
        int queryId)
    {
        var names = ImmutableArray.CreateBuilder<string>();
        var hasInvalidNames = false;

        foreach (var attribute in targetType.GetAttributes())
        {
            if (!SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, queryEventTypesAttribute))
            {
                continue;
            }

            if (attribute.ConstructorArguments.IsDefaultOrEmpty)
            {
                continue;
            }

            if (attribute.ConstructorArguments.Length > 1 &&
                (attribute.ConstructorArguments[0].Value is not int attributeQueryId ||
                 attributeQueryId != queryId))
            {
                continue;
            }

            var valuesArgument = attribute.ConstructorArguments.Length == 1
                ? attribute.ConstructorArguments[0]
                : attribute.ConstructorArguments[1];

            if (valuesArgument.Kind != TypedConstantKind.Array ||
                valuesArgument.Values.IsDefaultOrEmpty)
            {
                continue;
            }

            foreach (var value in valuesArgument.Values)
            {
                if (value.Value is not string rawName)
                {
                    continue;
                }

                var name = rawName.Trim();

                if (name.Length == 0)
                {
                    continue;
                }

                if (!EventTypeNameValidation.IsValid(rawName))
                {
                    hasInvalidNames = true;
                    continue;
                }

                names.Add(name);
            }
        }

        return new QueryEventTypeSelection(names.ToImmutable(), hasInvalidNames);
    }
}
