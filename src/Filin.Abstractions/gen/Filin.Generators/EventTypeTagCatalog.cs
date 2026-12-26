using System.Collections.Immutable;

using Microsoft.CodeAnalysis;

namespace Filin.Generators;

/// <summary>
/// Indexes tags that event types declared with <c>[EventType]</c> can produce.
/// </summary>
sealed class EventTypeTagCatalog
{
    readonly Dictionary<string, EventTypeTagInfo> _tagsByEventType;

    EventTypeTagCatalog(Dictionary<string, EventTypeTagInfo> tagsByEventType)
    {
        _tagsByEventType = tagsByEventType;
    }

    internal static EventTypeTagCatalog Create(
        Compilation compilation,
        INamedTypeSymbol eventTypeAttribute,
        INamedTypeSymbol eventTagAttribute)
    {
        var tagsByEventType = new Dictionary<string, EventTypeTagInfo>(StringComparer.Ordinal);
        var visitedAssemblies = new HashSet<string>(StringComparer.Ordinal);
        var abstractionsAssemblyName = eventTypeAttribute.ContainingAssembly.Name;

        AddAssemblyTypes(
            compilation.Assembly,
            eventTypeAttribute,
            eventTagAttribute,
            tagsByEventType,
            visitedAssemblies,
            addToVisited: true);

        foreach (var reference in compilation.References)
        {
            if (compilation.GetAssemblyOrModuleSymbol(reference) is not IAssemblySymbol assembly ||
                !UsesAbstractions(assembly, abstractionsAssemblyName) ||
                !visitedAssemblies.Add(assembly.Identity.GetDisplayName()))
            {
                continue;
            }

            AddAssemblyTypes(
                assembly,
                eventTypeAttribute,
                eventTagAttribute,
                tagsByEventType,
                visitedAssemblies,
                addToVisited: false);
        }

        return new EventTypeTagCatalog(tagsByEventType);
    }

    internal bool CanMatchQueryTagParameter(IEnumerable<string> eventTypes, string tagParameter)
    {
        foreach (var eventType in eventTypes)
        {
            if (!_tagsByEventType.TryGetValue(eventType, out var tags) || tags.HasUnknownTags)
            {
                return true;
            }

            if (tags.CanMatchTagParameter(tagParameter))
            {
                return true;
            }
        }

        return false;
    }

    internal bool CanMatchQueryTag(IEnumerable<string> eventTypes, string queryTag)
    {
        foreach (var eventType in eventTypes)
        {
            if (!_tagsByEventType.TryGetValue(eventType, out var tags) || tags.HasUnknownTags)
            {
                return true;
            }

            if (tags.CanMatchTag(queryTag))
            {
                return true;
            }
        }

        return false;
    }

    internal ImmutableArray<string> GetAvailableTagParameters(IEnumerable<string> eventTypes, int maxCount = 5)
    {
        var candidates = new HashSet<string>(StringComparer.Ordinal);

        foreach (var eventType in eventTypes)
        {
            if (!_tagsByEventType.TryGetValue(eventType, out var tags) || tags.HasUnknownTags)
            {
                continue;
            }

            foreach (var tag in tags.FixedTags)
            {
                AddSegmentPrefixes(candidates, tag, includeFull: false);
            }

            foreach (var tagPrefix in tags.DynamicTagPrefixes)
            {
                AddSegmentPrefixes(candidates, tagPrefix, includeFull: true);
            }
        }

        return [.. candidates.OrderBy(static item => item, StringComparer.Ordinal).Take(maxCount)];
    }

    internal ImmutableArray<string> GetAvailableQueryTags(IEnumerable<string> eventTypes, int maxCount = 5)
    {
        var candidates = new HashSet<string>(StringComparer.Ordinal);

        foreach (var eventType in eventTypes)
        {
            if (!_tagsByEventType.TryGetValue(eventType, out var tags) || tags.HasUnknownTags)
            {
                continue;
            }

            foreach (var tag in tags.FixedTags)
            {
                _ = candidates.Add(tag);
            }

            foreach (var tagPrefix in tags.DynamicTagPrefixes)
            {
                _ = candidates.Add(tagPrefix + Constants.TagSuffixSeparator + "*");
            }
        }

        return [.. candidates.OrderBy(static item => item, StringComparer.Ordinal).Take(maxCount)];
    }

    static void AddSegmentPrefixes(HashSet<string> target, string value, bool includeFull)
    {
        var searchStart = 0;

        while (true)
        {
            var separatorIndex = value.IndexOf(Constants.TagSuffixSeparator, searchStart);

            if (separatorIndex <= 0)
            {
                break;
            }

            _ = target.Add(value.Substring(0, separatorIndex));
            searchStart = separatorIndex + 1;
        }

        if (includeFull && value.Length > 0)
        {
            _ = target.Add(value);
        }
    }

    static void AddAssemblyTypes(
        IAssemblySymbol assembly,
        INamedTypeSymbol eventTypeAttribute,
        INamedTypeSymbol eventTagAttribute,
        Dictionary<string, EventTypeTagInfo> tagsByEventType,
        HashSet<string> visitedAssemblies,
        bool addToVisited)
    {
        if (addToVisited)
        {
            _ = visitedAssemblies.Add(assembly.Identity.GetDisplayName());
        }

        VisitNamespace(
            assembly.GlobalNamespace,
            eventTypeAttribute,
            eventTagAttribute,
            tagsByEventType);
    }

    static void VisitNamespace(
        INamespaceSymbol namespaceSymbol,
        INamedTypeSymbol eventTypeAttribute,
        INamedTypeSymbol eventTagAttribute,
        Dictionary<string, EventTypeTagInfo> tagsByEventType)
    {
        foreach (var type in namespaceSymbol.GetTypeMembers())
        {
            VisitType(type, eventTypeAttribute, eventTagAttribute, tagsByEventType);
        }

        foreach (var nestedNamespace in namespaceSymbol.GetNamespaceMembers())
        {
            VisitNamespace(nestedNamespace, eventTypeAttribute, eventTagAttribute, tagsByEventType);
        }
    }

    static void VisitType(
        INamedTypeSymbol type,
        INamedTypeSymbol eventTypeAttribute,
        INamedTypeSymbol eventTagAttribute,
        Dictionary<string, EventTypeTagInfo> tagsByEventType)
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
                TryGetVersion(attribute.ConstructorArguments[1].Value, out var declaredVersion))
            {
                version = declaredVersion;
            }

            var canonicalName = EventTypeNameValidation.GetCanonicalName(rawName, version);
            var tags = CollectTags(type, eventTagAttribute);

            if (tagsByEventType.TryGetValue(canonicalName, out var existing))
            {
                existing.Merge(tags);
            }
            else
            {
                tagsByEventType.Add(canonicalName, tags);
            }
        }

        foreach (var nestedType in type.GetTypeMembers())
        {
            VisitType(nestedType, eventTypeAttribute, eventTagAttribute, tagsByEventType);
        }
    }

    static EventTypeTagInfo CollectTags(INamedTypeSymbol type, INamedTypeSymbol eventTagAttribute)
    {
        var tags = new EventTypeTagInfo();

        if (HasUserGetTagsMethod(type))
        {
            tags.HasUnknownTags = true;
            return tags;
        }

        foreach (var attribute in type.GetAttributes())
        {
            AddTag(attribute, eventTagAttribute, tags.FixedTags);
        }

        foreach (var member in type.GetMembers())
        {
            if (member is IPropertySymbol property)
            {
                foreach (var attribute in property.GetAttributes())
                {
                    AddTag(attribute, eventTagAttribute, tags.DynamicTagPrefixes);
                }
            }
            else if (member is IMethodSymbol { MethodKind: MethodKind.Constructor } constructor)
            {
                foreach (var parameter in constructor.Parameters)
                {
                    foreach (var attribute in parameter.GetAttributes())
                    {
                        AddTag(attribute, eventTagAttribute, tags.DynamicTagPrefixes);
                    }
                }
            }
        }

        return tags;
    }

    static void AddTag(
        AttributeData attribute,
        INamedTypeSymbol eventTagAttribute,
        HashSet<string> target)
    {
        if (!SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, eventTagAttribute) ||
            attribute.ConstructorArguments.IsDefaultOrEmpty ||
            attribute.ConstructorArguments[0].Value is not string rawTag)
        {
            return;
        }

        var tag = rawTag.Trim();

        if (tag.Length > 0)
        {
            _ = target.Add(tag);
        }
    }

    static bool HasUserGetTagsMethod(INamedTypeSymbol type)
    {
        for (INamedTypeSymbol? current = type; current is not null; current = current.BaseType)
        {
            var isBase = !SymbolEqualityComparer.Default.Equals(current, type);

            foreach (var method in current.GetMembers().OfType<IMethodSymbol>())
            {
                if (method.Parameters.Length != 0)
                {
                    continue;
                }

                if (isBase &&
                    (method.IsStatic || method.IsAbstract || method.DeclaredAccessibility == Accessibility.Private))
                {
                    continue;
                }

                if (string.Equals(method.Name, Constants.GetTagsMethod, StringComparison.Ordinal))
                {
                    return true;
                }

                foreach (var explicitImplementation in method.ExplicitInterfaceImplementations)
                {
                    if (string.Equals(explicitImplementation.Name, Constants.GetTagsMethod, StringComparison.Ordinal))
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    static bool TryGetVersion(object? value, out uint version)
    {
        switch (value)
        {
            case uint uintValue:
                version = uintValue;
                return true;
            case int intValue when intValue >= 0:
                version = (uint)intValue;
                return true;
            default:
                version = 0;
                return false;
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

    sealed class EventTypeTagInfo
    {
        internal HashSet<string> FixedTags { get; } = [];

        internal HashSet<string> DynamicTagPrefixes { get; } = [];

        internal bool HasUnknownTags { get; set; }

        internal void Merge(EventTypeTagInfo other)
        {
            HasUnknownTags |= other.HasUnknownTags;
            FixedTags.UnionWith(other.FixedTags);
            DynamicTagPrefixes.UnionWith(other.DynamicTagPrefixes);
        }

        internal bool CanMatchTagParameter(string tagParameter)
        {
            var targetPrefix = tagParameter + Constants.TagSuffixSeparator;

            foreach (var tag in FixedTags)
            {
                if (tag.StartsWith(targetPrefix, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            foreach (var tagPrefix in DynamicTagPrefixes)
            {
                if ((tagPrefix + Constants.TagSuffixSeparator).StartsWith(targetPrefix, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        internal bool CanMatchTag(string queryTag)
        {
            if (FixedTags.Contains(queryTag))
            {
                return true;
            }

            foreach (var tagPrefix in DynamicTagPrefixes)
            {
                if (queryTag.StartsWith(tagPrefix + Constants.TagSuffixSeparator, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
