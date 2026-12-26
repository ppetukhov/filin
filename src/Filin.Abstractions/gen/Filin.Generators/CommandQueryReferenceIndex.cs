using System.Collections.Immutable;

using Microsoft.CodeAnalysis;

namespace Filin.Generators;

/// <summary>
/// Indexes command and query types from referenced assemblies by their state type.
/// </summary>
sealed class CommandQueryReferenceIndex
{
    readonly Dictionary<INamedTypeSymbol, ImmutableArray<CommandQueryReferenceInfo>> _commandsByState;

    CommandQueryReferenceIndex(Dictionary<INamedTypeSymbol, ImmutableArray<CommandQueryReferenceInfo>> commandsByState)
    {
        _commandsByState = commandsByState;
    }

    internal static CommandQueryReferenceIndex Create(
        Compilation compilation,
        INamedTypeSymbol commandInterface,
        INamedTypeSymbol queryInterface,
        INamedTypeSymbol eventTagAttribute,
        INamedTypeSymbol? generatedCodeAttribute)
    {
        var commandsByState = new Dictionary<INamedTypeSymbol, List<CommandQueryReferenceInfo>>(SymbolEqualityComparer.Default);
        var visitedAssemblies = new HashSet<string>(StringComparer.Ordinal);
        var abstractionsAssemblyName = commandInterface.ContainingAssembly.Name;

        foreach (var reference in compilation.References)
        {
            if (compilation.GetAssemblyOrModuleSymbol(reference) is not IAssemblySymbol assembly ||
                !UsesAbstractions(assembly, abstractionsAssemblyName) ||
                !visitedAssemblies.Add(assembly.Identity.GetDisplayName()))
            {
                continue;
            }

            VisitNamespace(
                assembly.GlobalNamespace,
                commandInterface,
                queryInterface,
                eventTagAttribute,
                generatedCodeAttribute,
                commandsByState);
        }

        var result = new Dictionary<INamedTypeSymbol, ImmutableArray<CommandQueryReferenceInfo>>(SymbolEqualityComparer.Default);

        foreach (var pair in commandsByState)
        {
            result.Add(
                pair.Key,
                [.. pair.Value
                    .OrderBy(static info => info.Type.ToDisplayString(), StringComparer.Ordinal)]);
        }

        return new CommandQueryReferenceIndex(result);
    }

    internal bool TryGetCommands(
        INamedTypeSymbol stateType,
        out ImmutableArray<CommandQueryReferenceInfo> commands) =>
        _commandsByState.TryGetValue(stateType, out commands);

    static void VisitNamespace(
        INamespaceSymbol namespaceSymbol,
        INamedTypeSymbol commandInterface,
        INamedTypeSymbol queryInterface,
        INamedTypeSymbol eventTagAttribute,
        INamedTypeSymbol? generatedCodeAttribute,
        Dictionary<INamedTypeSymbol, List<CommandQueryReferenceInfo>> commandsByState)
    {
        foreach (var type in namespaceSymbol.GetTypeMembers())
        {
            VisitType(
                type,
                commandInterface,
                queryInterface,
                eventTagAttribute,
                generatedCodeAttribute,
                commandsByState);
        }

        foreach (var nestedNamespace in namespaceSymbol.GetNamespaceMembers())
        {
            VisitNamespace(
                nestedNamespace,
                commandInterface,
                queryInterface,
                eventTagAttribute,
                generatedCodeAttribute,
                commandsByState);
        }
    }

    static void VisitType(
        INamedTypeSymbol type,
        INamedTypeSymbol commandInterface,
        INamedTypeSymbol queryInterface,
        INamedTypeSymbol eventTagAttribute,
        INamedTypeSymbol? generatedCodeAttribute,
        Dictionary<INamedTypeSymbol, List<CommandQueryReferenceInfo>> commandsByState)
    {
        if (type.TypeKind is TypeKind.Class or TypeKind.Struct &&
            !type.IsGenericType &&
            !HasUserGetTagsMethod(type, generatedCodeAttribute))
        {
            ImmutableArray<EventTagInfo>? tags = null;

            foreach (var implementedInterface in type.AllInterfaces)
            {
                var originalDefinition = implementedInterface.OriginalDefinition;

                if ((!SymbolEqualityComparer.Default.Equals(originalDefinition, commandInterface) &&
                     !SymbolEqualityComparer.Default.Equals(originalDefinition, queryInterface)) ||
                    implementedInterface.TypeArguments.Length != 1 ||
                    implementedInterface.TypeArguments[0] is not INamedTypeSymbol stateType)
                {
                    continue;
                }

                tags ??= CollectTags(type, eventTagAttribute);

                if (tags.Value.IsDefaultOrEmpty)
                {
                    continue;
                }

                if (!commandsByState.TryGetValue(stateType, out var commands))
                {
                    commands = [];
                    commandsByState.Add(stateType, commands);
                }

                if (!commands.Any(command => SymbolEqualityComparer.Default.Equals(command.Type, type)))
                {
                    commands.Add(new CommandQueryReferenceInfo(type, tags.Value));
                }
            }
        }

        foreach (var nestedType in type.GetTypeMembers())
        {
            VisitType(
                nestedType,
                commandInterface,
                queryInterface,
                eventTagAttribute,
                generatedCodeAttribute,
                commandsByState);
        }
    }

    static ImmutableArray<EventTagInfo> CollectTags(
        INamedTypeSymbol type,
        INamedTypeSymbol eventTagAttribute)
    {
        var tags = new List<EventTagInfo>();
        var seen = new HashSet<(string Tag, bool IsDynamic)>();

        void AddAttributes(IEnumerable<AttributeData> attributes, bool isDynamic)
        {
            foreach (var attribute in attributes)
            {
                if (!SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, eventTagAttribute) ||
                    attribute.ConstructorArguments.IsDefaultOrEmpty ||
                    attribute.ConstructorArguments[0].Value is not string rawTag)
                {
                    continue;
                }

                var tag = rawTag.Trim();

                if (tag.Length > 0 && seen.Add((tag, isDynamic)))
                {
                    tags.Add(new EventTagInfo(tag, isDynamic));
                }
            }
        }

        AddAttributes(type.GetAttributes(), isDynamic: false);

        foreach (var member in type.GetMembers())
        {
            if (member is IPropertySymbol property)
            {
                AddAttributes(property.GetAttributes(), isDynamic: true);
            }
            else if (member is IMethodSymbol { MethodKind: MethodKind.Constructor } constructor)
            {
                foreach (var parameter in constructor.Parameters)
                {
                    AddAttributes(parameter.GetAttributes(), isDynamic: true);
                }
            }
        }

        return [.. tags];
    }

    static bool HasUserGetTagsMethod(INamedTypeSymbol type, INamedTypeSymbol? generatedCodeAttribute)
    {
        for (var current = type; current is not null; current = current.BaseType)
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

                var isGetTags = string.Equals(method.Name, Constants.GetTagsMethod, StringComparison.Ordinal);

                if (!isGetTags)
                {
                    foreach (var explicitImplementation in method.ExplicitInterfaceImplementations)
                    {
                        if (string.Equals(explicitImplementation.Name, Constants.GetTagsMethod, StringComparison.Ordinal))
                        {
                            isGetTags = true;
                            break;
                        }
                    }
                }

                if (isGetTags &&
                    !CommandQueryEventTagAnalysis.HasGeneratedCodeAttribute(method, generatedCodeAttribute))
                {
                    return true;
                }
            }
        }

        return false;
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

sealed record CommandQueryReferenceInfo(INamedTypeSymbol Type, ImmutableArray<EventTagInfo> Tags);

readonly record struct EventTagInfo(string Tag, bool IsDynamic);
