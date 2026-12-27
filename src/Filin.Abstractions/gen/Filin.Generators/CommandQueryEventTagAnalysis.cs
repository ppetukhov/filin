using System.Collections.Immutable;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Filin.Generators;

/// <summary>
/// Discovers projectors and compares command/query event tags with projector query tag parameters.
/// </summary>
sealed class ProjectorTagIndex
{
    readonly Dictionary<INamedTypeSymbol, ImmutableArray<string>> _sourceTagsByState;
    readonly Dictionary<INamedTypeSymbol, ImmutableArray<INamedTypeSymbol>> _sourceProjectorsByState;

    ProjectorTagIndex(
        Dictionary<INamedTypeSymbol, ImmutableArray<string>> sourceTagsByState,
        Dictionary<INamedTypeSymbol, ImmutableArray<INamedTypeSymbol>> sourceProjectorsByState)
    {
        _sourceTagsByState = sourceTagsByState;
        _sourceProjectorsByState = sourceProjectorsByState;
    }

    internal static ProjectorTagIndex Create(
        Compilation compilation,
        INamedTypeSymbol projectorInterface,
        INamedTypeSymbol queryTagParametersAttribute)
    {
        var tagsByState = new Dictionary<INamedTypeSymbol, HashSet<string>>(SymbolEqualityComparer.Default);
        var sourceProjectorsByState = new Dictionary<INamedTypeSymbol, List<INamedTypeSymbol>>(SymbolEqualityComparer.Default);
        var visitedAssemblies = new HashSet<string>(StringComparer.Ordinal);
        var abstractionsAssemblyName = projectorInterface.ContainingAssembly.Name;
        var chainedProjectorInterface = compilation.GetTypeByMetadataName(Constants.IChainedProjectorMetadataName);
        var chainStageTagAttribute = compilation.GetTypeByMetadataName(Constants.ChainStageTagAttribute);

        AddAssembly(
            compilation.Assembly,
            projectorInterface,
            chainedProjectorInterface,
            queryTagParametersAttribute,
            chainStageTagAttribute,
            tagsByState,
            sourceProjectorsByState,
            visitedAssemblies,
            addToVisited: true,
            isSource: true);

        foreach (var reference in compilation.References)
        {
            if (compilation.GetAssemblyOrModuleSymbol(reference) is not IAssemblySymbol assembly ||
                !UsesAbstractions(assembly, abstractionsAssemblyName) ||
                !visitedAssemblies.Add(assembly.Identity.GetDisplayName()))
            {
                continue;
            }

            AddAssembly(
                assembly,
                projectorInterface,
                chainedProjectorInterface,
                queryTagParametersAttribute,
                chainStageTagAttribute,
                tagsByState,
                sourceProjectorsByState,
                visitedAssemblies,
                addToVisited: false,
                isSource: false);
        }

        var result = new Dictionary<INamedTypeSymbol, ImmutableArray<string>>(SymbolEqualityComparer.Default);

        foreach (var pair in tagsByState)
        {
            result.Add(pair.Key, [.. pair.Value.OrderBy(static tag => tag, StringComparer.Ordinal)]);
        }

        var sourceProjectors = new Dictionary<INamedTypeSymbol, ImmutableArray<INamedTypeSymbol>>(SymbolEqualityComparer.Default);

        foreach (var pair in sourceProjectorsByState)
        {
            sourceProjectors.Add(
                pair.Key,
                [.. pair.Value
                    .OrderBy(static type => type.ToDisplayString(), StringComparer.Ordinal)]);
        }

        return new ProjectorTagIndex(result, sourceProjectors);
    }

    internal bool TryGetSourceTags(INamedTypeSymbol stateType, out ImmutableArray<string> sourceTags) =>
        _sourceTagsByState.TryGetValue(stateType, out sourceTags);

    internal bool IsPrimarySourceProjector(INamedTypeSymbol stateType, INamedTypeSymbol projectorType) =>
        _sourceProjectorsByState.TryGetValue(stateType, out var projectors) &&
        projectors.Length > 0 &&
        SymbolEqualityComparer.Default.Equals(projectors[0], projectorType);

    internal INamedTypeSymbol? GetPrimarySourceProjector(INamedTypeSymbol stateType) =>
        _sourceProjectorsByState.TryGetValue(stateType, out var projectors) && projectors.Length > 0
            ? projectors[0]
            : null;

    internal ImmutableArray<string> GetReplacementTags(
        IEnumerable<INamedTypeSymbol> stateTypes,
        bool isDynamic,
        string currentTag)
    {
        if (!isDynamic)
        {
            return [];
        }

        var candidates = new HashSet<string>(StringComparer.Ordinal);

        foreach (var stateType in stateTypes)
        {
            if (!TryGetSourceTags(stateType, out var sourceTags))
            {
                continue;
            }

            foreach (var sourceTag in sourceTags)
            {
                if (!string.Equals(sourceTag, currentTag, StringComparison.Ordinal))
                {
                    _ = candidates.Add(sourceTag);
                }
            }
        }

        return [.. candidates.OrderBy(static tag => tag, StringComparer.Ordinal)];
    }

    static void AddAssembly(
        IAssemblySymbol assembly,
        INamedTypeSymbol projectorInterface,
        INamedTypeSymbol? chainedProjectorInterface,
        INamedTypeSymbol queryTagParametersAttribute,
        INamedTypeSymbol? chainStageTagAttribute,
        Dictionary<INamedTypeSymbol, HashSet<string>> tagsByState,
        Dictionary<INamedTypeSymbol, List<INamedTypeSymbol>> sourceProjectorsByState,
        HashSet<string> visitedAssemblies,
        bool addToVisited,
        bool isSource)
    {
        if (addToVisited)
        {
            _ = visitedAssemblies.Add(assembly.Identity.GetDisplayName());
        }

        VisitNamespace(
            assembly.GlobalNamespace,
            projectorInterface,
            chainedProjectorInterface,
            queryTagParametersAttribute,
            chainStageTagAttribute,
            tagsByState,
            sourceProjectorsByState,
            isSource);
    }

    static void VisitNamespace(
        INamespaceSymbol namespaceSymbol,
        INamedTypeSymbol projectorInterface,
        INamedTypeSymbol? chainedProjectorInterface,
        INamedTypeSymbol queryTagParametersAttribute,
        INamedTypeSymbol? chainStageTagAttribute,
        Dictionary<INamedTypeSymbol, HashSet<string>> tagsByState,
        Dictionary<INamedTypeSymbol, List<INamedTypeSymbol>> sourceProjectorsByState,
        bool isSource)
    {
        foreach (var type in namespaceSymbol.GetTypeMembers())
        {
            VisitType(
                type,
                projectorInterface,
                chainedProjectorInterface,
                queryTagParametersAttribute,
                chainStageTagAttribute,
                tagsByState,
                sourceProjectorsByState,
                isSource);
        }

        foreach (var nestedNamespace in namespaceSymbol.GetNamespaceMembers())
        {
            VisitNamespace(
                nestedNamespace,
                projectorInterface,
                chainedProjectorInterface,
                queryTagParametersAttribute,
                chainStageTagAttribute,
                tagsByState,
                sourceProjectorsByState,
                isSource);
        }
    }

    static void VisitType(
        INamedTypeSymbol type,
        INamedTypeSymbol projectorInterface,
        INamedTypeSymbol? chainedProjectorInterface,
        INamedTypeSymbol queryTagParametersAttribute,
        INamedTypeSymbol? chainStageTagAttribute,
        Dictionary<INamedTypeSymbol, HashSet<string>> tagsByState,
        Dictionary<INamedTypeSymbol, List<INamedTypeSymbol>> sourceProjectorsByState,
        bool isSource)
    {
        if (type.TypeKind is TypeKind.Class or TypeKind.Struct &&
            !type.IsGenericType)
        {
            var isChainedProjector = chainedProjectorInterface is not null &&
                type.AllInterfaces.Any(implementedInterface =>
                    SymbolEqualityComparer.Default.Equals(implementedInterface.OriginalDefinition, chainedProjectorInterface));
            IEnumerable<string> collectedSourceTags = isChainedProjector && chainStageTagAttribute is not null
                ? CollectChainCommandSourceTags(type, chainStageTagAttribute)
                : CollectSourceTags(type, queryTagParametersAttribute);

            foreach (var implementedInterface in type.AllInterfaces)
            {
                if (!SymbolEqualityComparer.Default.Equals(implementedInterface.OriginalDefinition, projectorInterface) ||
                    implementedInterface.TypeArguments.Length != 1)
                {
                    continue;
                }

                if (implementedInterface.TypeArguments[0] is not INamedTypeSymbol stateType)
                {
                    continue;
                }

                if (!tagsByState.TryGetValue(stateType, out var sourceTags))
                {
                    sourceTags = [];
                    tagsByState.Add(stateType, sourceTags);
                }

                foreach (var sourceTag in collectedSourceTags)
                {
                    _ = sourceTags.Add(sourceTag);
                }

                if (isSource)
                {
                    if (!sourceProjectorsByState.TryGetValue(stateType, out var projectors))
                    {
                        projectors = [];
                        sourceProjectorsByState.Add(stateType, projectors);
                    }

                    if (!projectors.Any(projector => SymbolEqualityComparer.Default.Equals(projector, type)))
                    {
                        projectors.Add(type);
                    }
                }
            }
        }

        foreach (var nestedType in type.GetTypeMembers())
        {
            VisitType(
                nestedType,
                projectorInterface,
                chainedProjectorInterface,
                queryTagParametersAttribute,
                chainStageTagAttribute,
                tagsByState,
                sourceProjectorsByState,
                isSource);
        }
    }

    static IEnumerable<string> CollectChainCommandSourceTags(
        INamedTypeSymbol descriptorType,
        INamedTypeSymbol chainStageTagAttribute)
    {
        foreach (var attribute in descriptorType.GetAttributes())
        {
            if (!SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, chainStageTagAttribute))
            {
                continue;
            }

            string? tagParameter = null;
            string? from = null;
            var fromStage = 0;

            if (attribute.ConstructorArguments.Length > 1 &&
                attribute.ConstructorArguments[1].Value is string rawTagParameter)
            {
                var trimmed = rawTagParameter.Trim();

                if (trimmed.Length > 0)
                {
                    tagParameter = trimmed;
                }
            }

            foreach (var namedArgument in attribute.NamedArguments)
            {
                if (string.Equals(namedArgument.Key, Constants.FromStageProperty, StringComparison.Ordinal) &&
                    namedArgument.Value.Value is int fromStageValue)
                {
                    fromStage = fromStageValue;
                }
                else if (string.Equals(namedArgument.Key, Constants.FromProperty, StringComparison.Ordinal) &&
                    namedArgument.Value.Value is string rawFrom)
                {
                    var trimmed = rawFrom.Trim();

                    if (trimmed.Length > 0)
                    {
                        from = trimmed;
                    }
                }
            }

            if (fromStage != 0)
            {
                continue;
            }

            var sourceTag = from ?? tagParameter;

            if (!string.IsNullOrWhiteSpace(sourceTag))
            {
                yield return sourceTag!;
            }
        }
    }

    static IEnumerable<string> CollectSourceTags(
        INamedTypeSymbol projectorType,
        INamedTypeSymbol queryTagParametersAttribute)
    {
        foreach (var attribute in projectorType.GetAttributes())
        {
            if (!SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, queryTagParametersAttribute))
            {
                continue;
            }

            string? from = null;

            foreach (var namedArgument in attribute.NamedArguments)
            {
                if (string.Equals(namedArgument.Key, "From", StringComparison.Ordinal))
                {
                    if (namedArgument.Value.Value is string value)
                    {
                        var trimmed = value.Trim();

                        if (trimmed.Length > 0)
                        {
                            from = trimmed;
                        }
                    }

                    break;
                }
            }

            foreach (var tagParameter in GetTagParameters(attribute))
            {
                yield return from ?? tagParameter;
            }
        }
    }

    static ImmutableArray<string> GetTagParameters(AttributeData attribute)
    {
        var arguments = attribute.ConstructorArguments;

        if (arguments.IsDefaultOrEmpty)
        {
            return [];
        }

        ImmutableArray<TypedConstant> values;

        if (arguments.Length == 1)
        {
            values = arguments[0].Values;
        }
        else
        {
            values = arguments[1].Values;
        }

        if (values.IsDefaultOrEmpty)
        {
            return [];
        }

        var result = ImmutableArray.CreateBuilder<string>(values.Length);

        foreach (var value in values)
        {
            if (value.IsNull || value.Value is not string rawTag)
            {
                continue;
            }

            var tag = rawTag.Trim();

            if (tag.Length > 0)
            {
                result.Add(tag);
            }
        }

        return result.ToImmutable();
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

/// <summary>
/// Shared symbol and syntax helpers for the command/query event tag analyzer and code fix.
/// </summary>
static class CommandQueryEventTagAnalysis
{
    internal const string TargetAssemblyNameProperty = "Filin.TargetAssemblyName";
    internal const string TargetTypeMetadataNameProperty = "Filin.TargetTypeMetadataName";
    internal const string EventTagProperty = "Filin.EventTag";
    internal const string EventTagIsDynamicProperty = "Filin.EventTagIsDynamic";

    internal static ImmutableArray<INamedTypeSymbol> GetStateTypes(
        INamedTypeSymbol targetType,
        INamedTypeSymbol commandInterface,
        INamedTypeSymbol queryInterface)
    {
        var stateTypes = ImmutableArray.CreateBuilder<INamedTypeSymbol>();

        foreach (var implementedInterface in targetType.AllInterfaces)
        {
            var originalDefinition = implementedInterface.OriginalDefinition;

            if ((!SymbolEqualityComparer.Default.Equals(originalDefinition, commandInterface) &&
                 !SymbolEqualityComparer.Default.Equals(originalDefinition, queryInterface)) ||
                implementedInterface.TypeArguments.Length != 1)
            {
                continue;
            }

            if (implementedInterface.TypeArguments[0] is not INamedTypeSymbol stateType)
            {
                continue;
            }

            if (!stateTypes.Any(state => SymbolEqualityComparer.Default.Equals(state, stateType)))
            {
                stateTypes.Add(stateType);
            }
        }

        return stateTypes.ToImmutable();
    }

    internal static ImmutableArray<INamedTypeSymbol> GetProjectorStateTypes(
        INamedTypeSymbol projectorType,
        INamedTypeSymbol projectorInterface)
    {
        var stateTypes = ImmutableArray.CreateBuilder<INamedTypeSymbol>();

        foreach (var implementedInterface in projectorType.AllInterfaces)
        {
            if (!SymbolEqualityComparer.Default.Equals(implementedInterface.OriginalDefinition, projectorInterface) ||
                implementedInterface.TypeArguments.Length != 1 ||
                implementedInterface.TypeArguments[0] is not INamedTypeSymbol stateType)
            {
                continue;
            }

            if (!stateTypes.Any(state => SymbolEqualityComparer.Default.Equals(state, stateType)))
            {
                stateTypes.Add(stateType);
            }
        }

        return stateTypes.ToImmutable();
    }

    internal static string GetMetadataFullName(INamedTypeSymbol type)
    {
        var names = new List<string>();

        for (var current = type; current is not null; current = current.ContainingType)
        {
            names.Add(current.MetadataName);
        }

        names.Reverse();

        var typeName = string.Join("+", names);

        return type.ContainingNamespace.IsGlobalNamespace
            ? typeName
            : type.ContainingNamespace.ToDisplayString() + "." + typeName;
    }

    internal static bool HasGeneratedCodeAttribute(IMethodSymbol method, INamedTypeSymbol? generatedCodeAttribute)
    {
        if (generatedCodeAttribute is null)
        {
            return false;
        }

        foreach (var attribute in method.GetAttributes())
        {
            if (SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, generatedCodeAttribute))
            {
                return true;
            }
        }

        return false;
    }

    internal static bool IsTagUsed(string tag, bool isDynamic, string sourceTag)
    {
        var sourcePrefix = sourceTag + Constants.TagSuffixSeparator;

        return isDynamic
            ? string.Equals(tag, sourceTag, StringComparison.Ordinal) ||
              tag.StartsWith(sourcePrefix, StringComparison.Ordinal)
            : tag.StartsWith(sourcePrefix, StringComparison.Ordinal);
    }

    internal static bool HasUserGetTagsMethod(INamedTypeSymbol type)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            var isBase = !SymbolEqualityComparer.Default.Equals(current, type);

            foreach (var method in current.GetMembers().OfType<IMethodSymbol>())
            {
                if (method.Parameters.Length != 0 || IsGeneratedMethod(method))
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

    static bool IsGeneratedMethod(IMethodSymbol method)
    {
        if (method.DeclaringSyntaxReferences.IsDefaultOrEmpty)
        {
            return false;
        }

        foreach (var reference in method.DeclaringSyntaxReferences)
        {
            var root = reference.SyntaxTree.GetRoot();

            if (!root.GetLeadingTrivia().ToFullString().Contains("<auto-generated", StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    internal static bool TryGetEventTagInfo(
        AttributeData attribute,
        INamedTypeSymbol eventTagAttribute,
        out string tag,
        out bool isDynamic,
        out Location? location)
    {
        tag = string.Empty;
        isDynamic = false;
        location = null;

        if (!SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, eventTagAttribute) ||
            attribute.ConstructorArguments.IsDefaultOrEmpty ||
            attribute.ConstructorArguments[0].Value is not string rawTag)
        {
            return false;
        }

        var trimmedTag = rawTag.Trim();

        if (trimmedTag.Length == 0)
        {
            return false;
        }

        if (attribute.ApplicationSyntaxReference?.GetSyntax() is not AttributeSyntax attributeSyntax ||
            !TryGetAttributeSyntaxKind(attributeSyntax, out isDynamic))
        {
            return false;
        }

        tag = trimmedTag;
        location = GetAttributeValueLocation(attributeSyntax);

        return true;
    }

    internal static bool TryGetEventTagTarget(
        SemanticModel semanticModel,
        AttributeSyntax attribute,
        CancellationToken cancellationToken,
        out INamedTypeSymbol? targetType,
        out bool isDynamic)
    {
        targetType = null;

        if (!TryGetAttributeSyntaxKind(attribute, out isDynamic) ||
            attribute.Parent is not AttributeListSyntax { Parent: var parent })
        {
            return false;
        }

        var symbol = parent switch
        {
            TypeDeclarationSyntax declaration => semanticModel.GetDeclaredSymbol(declaration, cancellationToken),
            PropertyDeclarationSyntax property => semanticModel.GetDeclaredSymbol(property, cancellationToken),
            ParameterSyntax parameter => semanticModel.GetDeclaredSymbol(parameter, cancellationToken),
            _ => null
        };

        targetType = symbol switch
        {
            INamedTypeSymbol namedType => namedType,
            IPropertySymbol propertySymbol => propertySymbol.ContainingType,
            IParameterSymbol parameterSymbol => parameterSymbol.ContainingType,
            _ => null
        };

        return targetType is not null;
    }

    internal static ExpressionSyntax? GetAttributeValueExpression(AttributeSyntax attribute)
    {
        if (attribute.ArgumentList is null)
        {
            return null;
        }

        foreach (var argument in attribute.ArgumentList.Arguments)
        {
            if (argument.NameEquals is null)
            {
                return argument.Expression;
            }
        }

        return null;
    }

    static Location GetAttributeValueLocation(AttributeSyntax attribute)
    {
        var expression = GetAttributeValueExpression(attribute);

        return expression is not null
            ? expression.GetLocation()
            : attribute.GetLocation();
    }

    static bool TryGetAttributeSyntaxKind(AttributeSyntax attribute, out bool isDynamic)
    {
        isDynamic = false;

        if (attribute.Parent is not AttributeListSyntax { Parent: var parent })
        {
            return false;
        }

        switch (parent)
        {
            case TypeDeclarationSyntax:
                return true;
            case PropertyDeclarationSyntax:
                isDynamic = true;
                return true;
            case ParameterSyntax parameter when parameter.Parent?.Parent is RecordDeclarationSyntax:
                isDynamic = true;
                return true;
            default:
                return false;
        }
    }
}
