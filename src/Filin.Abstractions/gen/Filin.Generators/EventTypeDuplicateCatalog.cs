using System.Collections.Immutable;

using Microsoft.CodeAnalysis;

namespace Filin.Generators;

/// <summary>
/// Indexes event types declared with <c>[EventType]</c> in the current compilation and its references
/// to detect duplicate canonical names and find unused versions.
/// </summary>
sealed class EventTypeDuplicateCatalog
{
    readonly ImmutableDictionary<string, int> _counts;
    readonly ImmutableDictionary<string, ImmutableHashSet<uint>> _versionsByBaseName;
    readonly ImmutableDictionary<string, ImmutableArray<INamedTypeSymbol>> _typesByCanonicalName;

    EventTypeDuplicateCatalog(
        ImmutableDictionary<string, int> counts,
        ImmutableDictionary<string, ImmutableHashSet<uint>> versionsByBaseName,
        ImmutableDictionary<string, ImmutableArray<INamedTypeSymbol>> typesByCanonicalName)
    {
        _counts = counts;
        _versionsByBaseName = versionsByBaseName;
        _typesByCanonicalName = typesByCanonicalName;
    }

    internal static EventTypeDuplicateCatalog Create(Compilation compilation, INamedTypeSymbol eventTypeAttribute)
    {
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        var versionsByBaseName = new Dictionary<string, HashSet<uint>>(StringComparer.Ordinal);
        var typesByCanonicalName = new Dictionary<string, List<INamedTypeSymbol>>(StringComparer.Ordinal);
        var visitedAssemblies = new HashSet<string>(StringComparer.Ordinal);
        var abstractionsAssemblyName = eventTypeAttribute.ContainingAssembly.Name;

        visitedAssemblies.Add(compilation.Assembly.Identity.GetDisplayName());
        VisitNamespace(compilation.Assembly.GlobalNamespace, eventTypeAttribute, counts, versionsByBaseName, typesByCanonicalName);

        foreach (var reference in compilation.References)
        {
            if (compilation.GetAssemblyOrModuleSymbol(reference) is not IAssemblySymbol assembly ||
                !UsesAbstractions(assembly, abstractionsAssemblyName) ||
                !visitedAssemblies.Add(assembly.Identity.GetDisplayName()))
            {
                continue;
            }

            VisitNamespace(assembly.GlobalNamespace, eventTypeAttribute, counts, versionsByBaseName, typesByCanonicalName);
        }

        return new EventTypeDuplicateCatalog(
            counts.ToImmutableDictionary(
                static entry => entry.Key,
                static entry => entry.Value,
                StringComparer.Ordinal),
            versionsByBaseName.ToImmutableDictionary(
                static entry => entry.Key,
                static entry => entry.Value.ToImmutableHashSet(),
                StringComparer.Ordinal),
            typesByCanonicalName.ToImmutableDictionary(
                static entry => entry.Key,
                static entry => entry.Value.ToImmutableArray(),
                StringComparer.Ordinal));
    }

    internal bool HasDuplicate(string canonicalName) =>
        _counts.TryGetValue(canonicalName, out var count) && count > 1;

    internal Location? FindOtherDeclarationLocation(string canonicalName, INamedTypeSymbol currentType)
    {
        if (!_typesByCanonicalName.TryGetValue(canonicalName, out var types))
        {
            return null;
        }

        foreach (var type in types)
        {
            if (SymbolEqualityComparer.Default.Equals(type, currentType))
            {
                continue;
            }

            var location = type.Locations.FirstOrDefault(static item => item.IsInSource);

            if (location is not null)
            {
                return location;
            }
        }

        return null;
    }

    internal uint? FindNextVersion(string baseName, uint currentVersion, ISet<uint>? reservedVersions = null)
    {
        if (currentVersion == uint.MaxValue)
        {
            return null;
        }

        var usedVersions = _versionsByBaseName.TryGetValue(baseName, out var versions)
            ? versions
            : ImmutableHashSet<uint>.Empty;
        var candidate = currentVersion + 1;

        while (usedVersions.Contains(candidate) ||
            (reservedVersions is not null && reservedVersions.Contains(candidate)))
        {
            if (candidate == uint.MaxValue)
            {
                return null;
            }

            candidate++;
        }

        return candidate;
    }

    static void VisitNamespace(
        INamespaceSymbol namespaceSymbol,
        INamedTypeSymbol eventTypeAttribute,
        Dictionary<string, int> counts,
        Dictionary<string, HashSet<uint>> versionsByBaseName,
        Dictionary<string, List<INamedTypeSymbol>> typesByCanonicalName)
    {
        foreach (var type in namespaceSymbol.GetTypeMembers())
        {
            VisitType(type, eventTypeAttribute, counts, versionsByBaseName, typesByCanonicalName);
        }

        foreach (var nestedNamespace in namespaceSymbol.GetNamespaceMembers())
        {
            VisitNamespace(nestedNamespace, eventTypeAttribute, counts, versionsByBaseName, typesByCanonicalName);
        }
    }

    static void VisitType(
        INamedTypeSymbol type,
        INamedTypeSymbol eventTypeAttribute,
        Dictionary<string, int> counts,
        Dictionary<string, HashSet<uint>> versionsByBaseName,
        Dictionary<string, List<INamedTypeSymbol>> typesByCanonicalName)
    {
        foreach (var attribute in type.GetAttributes())
        {
            if (!SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, eventTypeAttribute) ||
                attribute.ConstructorArguments.IsDefaultOrEmpty ||
                attribute.ConstructorArguments[0].Value is not string rawName ||
                !EventTypeNameValidation.IsValidEventTypeName(rawName, attribute.ConstructorArguments.Length > 1))
            {
                continue;
            }

            var version = 0u;

            if (attribute.ConstructorArguments.Length > 1 &&
                EventTypeAttributeSyntax.TryGetUInt32(attribute.ConstructorArguments[1].Value, out var declaredVersion))
            {
                version = declaredVersion;
            }

            var canonicalName = EventTypeNameValidation.GetCanonicalName(rawName, version);

            counts[canonicalName] = counts.TryGetValue(canonicalName, out var count)
                ? count + 1
                : 1;

            if (!versionsByBaseName.TryGetValue(rawName, out var versions))
            {
                versions = [];
                versionsByBaseName.Add(rawName, versions);
            }

            versions.Add(version);

            if (!typesByCanonicalName.TryGetValue(canonicalName, out var types))
            {
                types = [];
                typesByCanonicalName.Add(canonicalName, types);
            }

            if (!types.Any(item => SymbolEqualityComparer.Default.Equals(item, type)))
            {
                types.Add(type);
            }
        }

        foreach (var nestedType in type.GetTypeMembers())
        {
            VisitType(nestedType, eventTypeAttribute, counts, versionsByBaseName, typesByCanonicalName);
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
