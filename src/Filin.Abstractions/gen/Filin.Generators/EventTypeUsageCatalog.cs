using System.Collections.Immutable;

using Microsoft.CodeAnalysis;

namespace Filin.Generators;

/// <summary>
/// Indexes canonical event type names referenced by <c>[QueryEventTypes]</c> in the current compilation
/// and assemblies that reference Filin.Abstractions.
/// </summary>
sealed class EventTypeUsageCatalog
{
    readonly ImmutableHashSet<string> _usedNames;

    EventTypeUsageCatalog(ImmutableHashSet<string> usedNames)
    {
        _usedNames = usedNames;
    }

    internal static EventTypeUsageCatalog Create(Compilation compilation, INamedTypeSymbol queryEventTypesAttribute)
    {
        var usedNames = new HashSet<string>(StringComparer.Ordinal);
        var visitedAssemblies = new HashSet<string>(StringComparer.Ordinal);
        var abstractionsAssemblyName = queryEventTypesAttribute.ContainingAssembly.Name;

        visitedAssemblies.Add(compilation.Assembly.Identity.GetDisplayName());
        VisitNamespace(compilation.Assembly.GlobalNamespace, queryEventTypesAttribute, usedNames);

        foreach (var reference in compilation.References)
        {
            if (compilation.GetAssemblyOrModuleSymbol(reference) is not IAssemblySymbol assembly ||
                !UsesAbstractions(assembly, abstractionsAssemblyName) ||
                !visitedAssemblies.Add(assembly.Identity.GetDisplayName()))
            {
                continue;
            }

            VisitNamespace(assembly.GlobalNamespace, queryEventTypesAttribute, usedNames);
        }

        return new EventTypeUsageCatalog(usedNames.ToImmutableHashSet(StringComparer.Ordinal));
    }

    internal bool Contains(string canonicalName) => _usedNames.Contains(canonicalName);

    static void VisitNamespace(
        INamespaceSymbol namespaceSymbol,
        INamedTypeSymbol queryEventTypesAttribute,
        HashSet<string> usedNames)
    {
        foreach (var type in namespaceSymbol.GetTypeMembers())
        {
            VisitType(type, queryEventTypesAttribute, usedNames);
        }

        foreach (var nestedNamespace in namespaceSymbol.GetNamespaceMembers())
        {
            VisitNamespace(nestedNamespace, queryEventTypesAttribute, usedNames);
        }
    }

    static void VisitType(
        INamedTypeSymbol type,
        INamedTypeSymbol queryEventTypesAttribute,
        HashSet<string> usedNames)
    {
        foreach (var attribute in type.GetAttributes())
        {
            if (!SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, queryEventTypesAttribute) ||
                attribute.ConstructorArguments.IsDefaultOrEmpty)
            {
                continue;
            }

            foreach (var argument in attribute.ConstructorArguments)
            {
                if (argument.Kind != TypedConstantKind.Array ||
                    argument.Values.IsDefaultOrEmpty)
                {
                    continue;
                }

                foreach (var value in argument.Values)
                {
                    if (value.Value is string eventTypeName && eventTypeName.Length > 0)
                    {
                        usedNames.Add(eventTypeName);
                    }
                }
            }
        }

        foreach (var nestedType in type.GetTypeMembers())
        {
            VisitType(nestedType, queryEventTypesAttribute, usedNames);
        }
    }

    static bool UsesAbstractions(IAssemblySymbol assembly, string abstractionsAssemblyName)
    {
        foreach (var module in assembly.Modules)
        {
            foreach (var reference in module.ReferencedAssemblySymbols)
            {
                if (string.Equals(reference.Name, abstractionsAssemblyName, StringComparison.Ordinal))
                {
                    return true;
                }
            }
        }

        return false;
    }
}
