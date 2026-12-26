using System.Collections.Immutable;
using System.Globalization;

using Microsoft.CodeAnalysis;

namespace Filin.Generators;

/// <summary>
/// Indexes event types declared with <c>[EventType]</c> in the current compilation and its references.
/// </summary>
sealed class EventTypeCatalog
{
    readonly ImmutableHashSet<string> _canonicalNames;
    readonly ImmutableArray<EventTypeDeclaration> _declarations;

    EventTypeCatalog(ImmutableHashSet<string> canonicalNames, ImmutableArray<EventTypeDeclaration> declarations)
    {
        _canonicalNames = canonicalNames;
        _declarations = declarations;
    }

    internal static EventTypeCatalog Create(Compilation compilation, INamedTypeSymbol eventTypeAttribute)
    {
        var declarations = new List<EventTypeDeclaration>();
        var canonicalNames = new HashSet<string>(StringComparer.Ordinal);
        var visitedAssemblies = new HashSet<string>(StringComparer.Ordinal);
        var abstractionsAssemblyName = eventTypeAttribute.ContainingAssembly.Name;

        AddAssemblyTypes(compilation.Assembly, eventTypeAttribute, declarations, canonicalNames, visitedAssemblies, includeAll: true);

        foreach (var reference in compilation.References)
        {
            if (compilation.GetAssemblyOrModuleSymbol(reference) is not IAssemblySymbol assembly ||
                !UsesAbstractions(assembly, abstractionsAssemblyName) ||
                !visitedAssemblies.Add(assembly.Identity.GetDisplayName()))
            {
                continue;
            }

            AddAssemblyTypes(assembly, eventTypeAttribute, declarations, canonicalNames, visitedAssemblies, includeAll: false);
        }

        return new EventTypeCatalog(
            canonicalNames.ToImmutableHashSet(StringComparer.Ordinal),
            declarations.ToImmutableArray());
    }

    internal bool Contains(string canonicalName) => _canonicalNames.Contains(canonicalName);

    internal ImmutableArray<string> FindVersions(string queryEventType)
    {
        var baseName = GetBaseName(queryEventType);
        var result = ImmutableArray.CreateBuilder<string>();

        foreach (var declaration in _declarations.OrderBy(static x => x.Version).ThenBy(static x => x.CanonicalName, StringComparer.Ordinal))
        {
            if (string.Equals(declaration.BaseName, baseName, StringComparison.Ordinal) &&
                !string.Equals(declaration.CanonicalName, queryEventType, StringComparison.Ordinal))
            {
                result.Add(declaration.CanonicalName);
            }
        }

        return result.ToImmutable();
    }

    internal ImmutableArray<string> FindSimilar(string queryEventType, int maxCount = 3)
    {
        if (maxCount <= 0 || _declarations.IsDefaultOrEmpty)
        {
            return [];
        }

        return
        [
            .. _declarations
                .Select(declaration => new
                {
                    declaration.CanonicalName,
                    Distance = GetLevenshteinDistance(queryEventType, declaration.CanonicalName)
                })
                .Where(candidate =>
                    candidate.Distance > 0 &&
                    candidate.Distance <= GetSimilarityThreshold(queryEventType, candidate.CanonicalName))
                .OrderBy(static candidate => candidate.Distance)
                .ThenBy(static candidate => candidate.CanonicalName, StringComparer.Ordinal)
                .Select(static candidate => candidate.CanonicalName)
                .Take(maxCount)
        ];
    }

    internal ImmutableArray<EventTypeSuggestion> FindSuggestions(string queryEventType, int maxCount = 3)
    {
        if (maxCount <= 0 || _declarations.IsDefaultOrEmpty)
        {
            return [];
        }

        var result = ImmutableArray.CreateBuilder<EventTypeSuggestion>();
        var names = new HashSet<string>(StringComparer.Ordinal);

        void Add(string canonicalName)
        {
            if (result.Count >= maxCount || !names.Add(canonicalName))
            {
                return;
            }

            var declaration = _declarations.First(item => string.Equals(item.CanonicalName, canonicalName, StringComparison.Ordinal));
            var location = declaration.Type.Locations.FirstOrDefault(static item => item.IsInSource);

            result.Add(new EventTypeSuggestion(canonicalName, location));
        }

        foreach (var version in FindVersions(queryEventType))
        {
            Add(version);
        }

        foreach (var similar in FindSimilar(queryEventType, maxCount))
        {
            Add(similar);
        }

        foreach (var declaration in _declarations.OrderBy(static item => item.CanonicalName, StringComparer.Ordinal))
        {
            Add(declaration.CanonicalName);
        }

        return result.ToImmutable();
    }

    internal static string GetBaseName(string eventType)
    {
        var separatorIndex = eventType.LastIndexOf('@');

        if (separatorIndex > 0 && separatorIndex < eventType.Length - 1)
        {
            var versionPart = eventType.Substring(separatorIndex + 1);
            var isDigitsOnly = true;

            foreach (var character in versionPart)
            {
                if (character < '0' || character > '9')
                {
                    isDigitsOnly = false;
                    break;
                }
            }

            if (isDigitsOnly &&
                uint.TryParse(versionPart, NumberStyles.None, CultureInfo.InvariantCulture, out _))
            {
                return eventType.Substring(0, separatorIndex);
            }
        }

        return eventType;
    }

    static void AddAssemblyTypes(
        IAssemblySymbol assembly,
        INamedTypeSymbol eventTypeAttribute,
        List<EventTypeDeclaration> declarations,
        HashSet<string> canonicalNames,
        HashSet<string> visitedAssemblies,
        bool includeAll)
    {
        if (includeAll)
        {
            visitedAssemblies.Add(assembly.Identity.GetDisplayName());
        }

        VisitNamespace(assembly.GlobalNamespace, eventTypeAttribute, declarations, canonicalNames);
    }

    static void VisitNamespace(
        INamespaceSymbol namespaceSymbol,
        INamedTypeSymbol eventTypeAttribute,
        List<EventTypeDeclaration> declarations,
        HashSet<string> canonicalNames)
    {
        foreach (var type in namespaceSymbol.GetTypeMembers())
        {
            VisitType(type, eventTypeAttribute, declarations, canonicalNames);
        }

        foreach (var nestedNamespace in namespaceSymbol.GetNamespaceMembers())
        {
            VisitNamespace(nestedNamespace, eventTypeAttribute, declarations, canonicalNames);
        }
    }

    static void VisitType(
        INamedTypeSymbol type,
        INamedTypeSymbol eventTypeAttribute,
        List<EventTypeDeclaration> declarations,
        HashSet<string> canonicalNames)
    {
        foreach (var attribute in type.GetAttributes())
        {
            if (!SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, eventTypeAttribute) ||
                attribute.ConstructorArguments.IsDefaultOrEmpty ||
                attribute.ConstructorArguments[0].Value is not string rawName)
            {
                continue;
            }

            var versionSpecified = attribute.ConstructorArguments.Length > 1;

            if (!EventTypeNameValidation.IsValidEventTypeName(rawName, versionSpecified))
            {
                continue;
            }

            var version = 0u;

            if (versionSpecified &&
                attribute.ConstructorArguments[1].Value is uint declaredVersion)
            {
                version = declaredVersion;
            }

            var canonicalName = EventTypeNameValidation.GetCanonicalName(rawName, version);

            if (canonicalNames.Add(canonicalName))
            {
                declarations.Add(new EventTypeDeclaration(rawName, version, canonicalName, type));
            }
        }

        foreach (var nestedType in type.GetTypeMembers())
        {
            VisitType(nestedType, eventTypeAttribute, declarations, canonicalNames);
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

    static int GetSimilarityThreshold(string left, string right)
    {
        var maxLength = Math.Max(left.Length, right.Length);
        var threshold = (maxLength + 2) / 3;

        return Math.Max(1, Math.Min(threshold, 4));
    }

    static int GetLevenshteinDistance(string left, string right)
    {
        if (left.Length == 0)
        {
            return right.Length;
        }

        if (right.Length == 0)
        {
            return left.Length;
        }

        var previous = new int[right.Length + 1];
        var current = new int[right.Length + 1];

        for (var index = 0; index <= right.Length; index++)
        {
            previous[index] = index;
        }

        for (var leftIndex = 1; leftIndex <= left.Length; leftIndex++)
        {
            current[0] = leftIndex;

            for (var rightIndex = 1; rightIndex <= right.Length; rightIndex++)
            {
                var substitutionCost = left[leftIndex - 1] == right[rightIndex - 1] ? 0 : 1;
                current[rightIndex] = Math.Min(
                    Math.Min(current[rightIndex - 1] + 1, previous[rightIndex] + 1),
                    previous[rightIndex - 1] + substitutionCost);
            }

            var swap = previous;
            previous = current;
            current = swap;
        }

        return previous[right.Length];
    }

    readonly record struct EventTypeDeclaration(
        string BaseName,
        uint Version,
        string CanonicalName,
        INamedTypeSymbol Type);
}

readonly record struct EventTypeSuggestion(string CanonicalName, Location? Location);
