using System.Collections.Immutable;

using Microsoft.CodeAnalysis;

namespace Filin.Generators;

/// <summary>
/// Resolves the event type names selected by <c>[QueryEventTypes]</c> for a specific query identifier.
/// An empty event type list means that any event type is allowed.
/// </summary>
readonly record struct QueryEventTypeSelection(
    ImmutableArray<string> Names,
    bool HasInvalidNames,
    bool HasDeclaration,
    bool AllowsAnyEventType)
{
    internal static QueryEventTypeSelection Get(
        INamedTypeSymbol targetType,
        INamedTypeSymbol queryEventTypesAttribute,
        int queryId)
    {
        var names = ImmutableArray.CreateBuilder<string>();
        var hasInvalidNames = false;
        var hasDeclaration = false;
        var allowsAnyEventType = false;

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

            hasDeclaration = true;

            var valuesArgument = attribute.ConstructorArguments.Length == 1
                ? attribute.ConstructorArguments[0]
                : attribute.ConstructorArguments[1];

            if (valuesArgument.Kind != TypedConstantKind.Array)
            {
                continue;
            }

            if (valuesArgument.Values.IsDefaultOrEmpty)
            {
                allowsAnyEventType = true;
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

        return new QueryEventTypeSelection(names.ToImmutable(), hasInvalidNames, hasDeclaration, allowsAnyEventType);
    }

    internal static ImmutableArray<int> GetQueryIds(
        INamedTypeSymbol targetType,
        INamedTypeSymbol queryEventTypesAttribute)
    {
        var queryIds = new HashSet<int>();

        foreach (var attribute in targetType.GetAttributes())
        {
            if (!SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, queryEventTypesAttribute) ||
                attribute.ConstructorArguments.IsDefaultOrEmpty)
            {
                continue;
            }

            if (attribute.ConstructorArguments.Length > 1)
            {
                if (attribute.ConstructorArguments[0].Value is int queryId)
                {
                    queryIds.Add(queryId);
                }

                continue;
            }

            queryIds.Add(0);
        }

        return [.. queryIds.OrderBy(static id => id)];
    }
}
