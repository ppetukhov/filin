using System.Collections.Immutable;
using System.Globalization;

using Filin.Generators.Specs;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Filin.Generators;

partial class CodeGenerator
{
    enum ChainTagSourceKind
    {
        Command,
        DerivedScalar,
        DerivedCollection,
    }

    sealed record ChainValueTypeInfo(
        bool IsCollection,
        bool ValueIsNullableValueType,
        bool ValueIsReferenceType,
        bool CollectionIsImmutableArray,
        bool ElementIsNullableValueType,
        bool ElementIsReferenceType);

    sealed record ChainTagSourceModel(
        string TagParameter,
        ChainTagSourceKind Kind,
        string? CommandTagName,
        int FromStage,
        string? FromStageStateProperty,
        string? FromStateProperty,
        ChainValueTypeInfo ValueType);

    sealed record ChainQueryItemModel(
        ImmutableArray<string> EventTypes,
        ImmutableArray<string> FixedTags,
        ImmutableArray<string> TagParameters,
        bool IsFanOut);

    sealed record ChainStageModel(
        int Stage,
        ObjectSpec ProjectorType,
        ObjectSpec StageStateType,
        string StateProperty,
        bool StatePropertyIsReferenceType,
        bool StatePropertyIsNullableValueType,
        ImmutableArray<string> DeclaredTagParameters,
        ImmutableArray<ChainQueryItemModel> QueryItems,
        ImmutableArray<string> EventTypes,
        bool AllowsAnyEventType,
        bool IsRoot,
        ImmutableArray<ChainTagSourceModel> TagSources);

    sealed record ChainDescriptor(
        ObjectSpec TargetType,
        string ProjectorId,
        string ProjectorName,
        uint Version,
        ObjectSpec? StateType,
        ImmutableArray<ChainStageModel> Stages,
        ImmutableArray<Diagnostic> Diagnostics,
        bool IsValid);

    static class ChainParser
    {
        internal static IncrementalValuesProvider<ChainDescriptor> ParseChainedProjectors(SyntaxValueProvider syntaxValueProvider)
            => syntaxValueProvider.ForAttributeWithMetadataName(
                Constants.ChainedProjectorAttribute,
                predicate: static (node, ct) =>
                {
                    ct.ThrowIfCancellationRequested();

#pragma warning disable IDE0072 // Add missing cases
                    return node.Kind() switch
                    {
                        SyntaxKind.RecordDeclaration or SyntaxKind.ClassDeclaration or SyntaxKind.StructDeclaration => true,
                        _ => false
                    };
#pragma warning restore IDE0072 // Add missing cases
                },
                transform: static (ctx, ct) =>
                {
                    ct.ThrowIfCancellationRequested();

                    if (ctx.TargetSymbol is not INamedTypeSymbol namedTypeSymbol)
                    {
                        return ImmutableArray<ChainDescriptor>.Empty;
                    }

                    return ImmutableArray.Create(Convert(ctx, namedTypeSymbol, ct));
                })
                .SelectMany(static (array, ct) => { ct.ThrowIfCancellationRequested(); return array; })
                .WithTrackingName($"select_{nameof(ChainDescriptor)}");

        static ChainDescriptor Convert(GeneratorAttributeSyntaxContext ctx, INamedTypeSymbol targetType, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            var compilation = ctx.SemanticModel.Compilation;
            var targetSpec = new ObjectSpec(targetType);
            var chainedProjectorAttribute = FindAttribute(ctx.Attributes, Constants.ChainedProjectorAttribute);
            var attributeLocation = chainedProjectorAttribute is null
                ? Location.None
                : GetAttributeLocation(chainedProjectorAttribute, token);
            var descriptorLocation = IsNone(attributeLocation)
                ? GetTypeLocation(targetType)
                : attributeLocation;

            var name = string.Empty;
            var version = 0u;

            if (chainedProjectorAttribute is not null)
            {
                if (chainedProjectorAttribute.ConstructorArguments.Length > 0 &&
                    chainedProjectorAttribute.ConstructorArguments[0].Value is string rawName)
                {
                    name = rawName.Trim();
                }

                if (chainedProjectorAttribute.ConstructorArguments.Length > 1 &&
                    chainedProjectorAttribute.ConstructorArguments[1].Value is uint rawVersion)
                {
                    version = rawVersion;
                }
            }

            var projectorId = name.Length == 0
                ? string.Empty
                : version == 0
                    ? name
                    : name + Constants.VersionSeparator + version.ToString(CultureInfo.InvariantCulture);

            var diagnostics = ImmutableArray.CreateBuilder<Diagnostic>();
            var descriptorDisplay = targetType.ToDisplayString();

            var chainedProjectorInterface = compilation.GetTypeByMetadataName(Constants.IChainedProjectorMetadataName);
            var projectorInterface = compilation.GetTypeByMetadataName(Constants.IProjectorMetadataName);
            var chainStageAttribute = compilation.GetTypeByMetadataName(Constants.ChainStageAttribute);
            var chainStageTagAttribute = compilation.GetTypeByMetadataName(Constants.ChainStageTagAttribute);
            var queryEventTypesAttribute = compilation.GetTypeByMetadataName(Constants.QueryEventTypesAttribute);
            var queryTagsAttribute = compilation.GetTypeByMetadataName(Constants.QueryTagsAttribute);
            var queryTagParametersAttribute = compilation.GetTypeByMetadataName(Constants.QueryTagParametersAttribute);

            if (chainedProjectorInterface is null ||
                projectorInterface is null ||
                chainStageAttribute is null ||
                chainStageTagAttribute is null ||
                queryEventTypesAttribute is null ||
                queryTagsAttribute is null ||
                queryTagParametersAttribute is null)
            {
                return new ChainDescriptor(targetSpec, projectorId, name, version, null, [], diagnostics.ToImmutable(), IsValid: false);
            }

            var stateType = ResolveCompositeStateType(
                targetType,
                chainedProjectorInterface,
                descriptorLocation,
                descriptorDisplay,
                diagnostics,
                token);

            if (stateType is null)
            {
                return new ChainDescriptor(targetSpec, projectorId, name, version, null, [], diagnostics.ToImmutable(), IsValid: false);
            }

            ValidateCompositeStateType(
                stateType,
                targetType,
                compilation,
                descriptorLocation,
                descriptorDisplay,
                diagnostics);

            var rawStages = ParseStages(
                targetType,
                stateType,
                compilation,
                projectorInterface,
                chainStageAttribute,
                descriptorDisplay,
                diagnostics,
                token);

            var declaredStages = rawStages
                .Where(static x => x.ActualStage > 0)
                .GroupBy(static x => x.ActualStage)
                .ToDictionary(static x => x.Key, static x => x.First());

            var queryDefinitions = new Dictionary<INamedTypeSymbol, StageQueryDefinition>(SymbolEqualityComparer.Default);

            foreach (var stage in rawStages)
            {
                token.ThrowIfCancellationRequested();

                if (stage.ProjectorType is null || queryDefinitions.ContainsKey(stage.ProjectorType))
                {
                    continue;
                }

                queryDefinitions[stage.ProjectorType] = ReadStageQueryDefinition(
                    stage.ProjectorType,
                    queryEventTypesAttribute,
                    queryTagsAttribute,
                    queryTagParametersAttribute);
            }

            ValidateDuplicateEventTypes(
                rawStages,
                queryDefinitions,
                descriptorDisplay,
                diagnostics,
                token);

            var tagSources = ParseTagSources(
                targetType,
                rawStages,
                declaredStages,
                queryDefinitions,
                chainStageTagAttribute,
                queryEventTypesAttribute,
                queryTagsAttribute,
                queryTagParametersAttribute,
                descriptorDisplay,
                diagnostics,
                token);

            var stages = ImmutableArray.CreateBuilder<ChainStageModel>(rawStages.Length);

            foreach (var stage in rawStages)
            {
                token.ThrowIfCancellationRequested();

                if (stage.ProjectorType is null ||
                    stage.ProjectorTypeSpec is null ||
                    stage.StageStateType is null ||
                    stage.StageStateTypeSpec is null ||
                    stage.StateProperty is null ||
                    stage.Stage <= 0 ||
                    !queryDefinitions.TryGetValue(stage.ProjectorType, out var definition))
                {
                    continue;
                }

                var stageSources = tagSources
                    .Where(source => source.Stage == stage.Stage)
                    .Select(static source => source.Model)
                    .ToImmutableArray();

                var items = definition.Items
                    .Select(item =>
                    {
                        var isFanOut = item.TagParameters.Any(parameter =>
                            stageSources.Any(source =>
                                source.Kind == ChainTagSourceKind.DerivedCollection &&
                                string.Equals(source.TagParameter, parameter, StringComparison.Ordinal)));

                        return item with { IsFanOut = isFanOut };
                    })
                    .ToImmutableArray();

                var isRoot = stageSources.All(static source => source.Kind == ChainTagSourceKind.Command);

                stages.Add(new ChainStageModel(
                    Stage: stage.Stage,
                    ProjectorType: stage.ProjectorTypeSpec,
                    StageStateType: stage.StageStateTypeSpec,
                    StateProperty: stage.StateProperty,
                    StatePropertyIsReferenceType: stage.StatePropertyIsReferenceType,
                    StatePropertyIsNullableValueType: stage.StatePropertyIsNullableValueType,
                    DeclaredTagParameters: definition.TagParameters,
                    QueryItems: items,
                    EventTypes: definition.EventTypes,
                    AllowsAnyEventType: definition.AllowsAnyEventType,
                    IsRoot: isRoot,
                    TagSources: stageSources));
            }

            var hasValidStages = stages.Count > 0 && stages.Count == rawStages.Length;
            var isValid = diagnostics.Count == 0 && stateType is not null && hasValidStages && name.Length > 0;

            return new ChainDescriptor(
                TargetType: targetSpec,
                ProjectorId: projectorId,
                ProjectorName: name,
                Version: version,
                StateType: stateType is not null ? new ObjectSpec(stateType) : null,
                Stages: stages.ToImmutable(),
                Diagnostics: diagnostics.ToImmutable(),
                IsValid: isValid);
        }

        static bool IsNone(Location location) => location.Kind == LocationKind.None;

        static AttributeData? FindAttribute(ImmutableArray<AttributeData> attributes, string metadataName)
        {
            foreach (var attribute in attributes)
            {
                if (attribute.AttributeClass is { } attributeClass &&
                    string.Equals(attributeClass.ToDisplayString(), metadataName, StringComparison.Ordinal))
                {
                    return attribute;
                }
            }

            return null;
        }

        static INamedTypeSymbol? ResolveCompositeStateType(
            INamedTypeSymbol targetType,
            INamedTypeSymbol chainedProjectorInterface,
            Location descriptorLocation,
            string descriptorDisplay,
            ImmutableArray<Diagnostic>.Builder diagnostics,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            var implementations = targetType.AllInterfaces
                .Where(item => SymbolEqualityComparer.Default.Equals(item.OriginalDefinition, chainedProjectorInterface))
                .ToImmutableArray();

            if (implementations.Length != 1 ||
                implementations[0].TypeArguments.Length != 1 ||
                implementations[0].TypeArguments[0] is not INamedTypeSymbol stateType)
            {
                diagnostics.Add(Diagnostic.Create(
                    DiagnosticDescriptors.InvalidChainedProjector,
                    descriptorLocation,
                    descriptorDisplay,
                    descriptorDisplay));
                return null;
            }

            return stateType;
        }

        static void ValidateCompositeStateType(
            INamedTypeSymbol stateType,
            INamedTypeSymbol targetType,
            Compilation compilation,
            Location descriptorLocation,
            string descriptorDisplay,
            ImmutableArray<Diagnostic>.Builder diagnostics)
        {
            var typeLocation = GetTypeLocation(stateType);
            var location = IsNone(typeLocation) ? descriptorLocation : typeLocation;

            if (stateType.TypeKind is not TypeKind.Class ||
                stateType.IsAbstract ||
                stateType.IsStatic ||
                !compilation.IsSymbolAccessibleWithin(stateType, targetType))
            {
                diagnostics.Add(Diagnostic.Create(
                    DiagnosticDescriptors.InvalidChainedProjector,
                    location,
                    descriptorDisplay,
                    stateType.ToDisplayString()));
                return;
            }

            var hasParameterlessConstructor = stateType.InstanceConstructors.Any(static constructor =>
                constructor.Parameters.Length == 0 &&
                constructor.DeclaredAccessibility == Accessibility.Public);

            if (!hasParameterlessConstructor)
            {
                diagnostics.Add(Diagnostic.Create(
                    DiagnosticDescriptors.InvalidChainedProjector,
                    location,
                    descriptorDisplay,
                    stateType.ToDisplayString()));
            }
        }

        static ImmutableArray<RawStage> ParseStages(
            INamedTypeSymbol targetType,
            INamedTypeSymbol? stateType,
            Compilation compilation,
            INamedTypeSymbol projectorInterface,
            INamedTypeSymbol chainStageAttribute,
            string descriptorDisplay,
            ImmutableArray<Diagnostic>.Builder diagnostics,
            CancellationToken token)
        {
            var stageAttributes = targetType.GetAttributes()
                .Where(attribute => SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, chainStageAttribute))
                .ToImmutableArray();

            if (stageAttributes.Length == 0)
            {
                diagnostics.Add(Diagnostic.Create(
                    DiagnosticDescriptors.InvalidChainedProjector,
                    GetTypeLocation(targetType),
                    descriptorDisplay,
                    descriptorDisplay));
                return [];
            }

            var result = ImmutableArray.CreateBuilder<RawStage>(stageAttributes.Length);
            var seenProperties = new HashSet<string>(StringComparer.Ordinal);

            for (var index = 0; index < stageAttributes.Length; index++)
            {
                token.ThrowIfCancellationRequested();

                var attribute = stageAttributes[index];
                var attributeLocation = GetAttributeLocation(attribute, token);
                var stageArgumentLocation = GetConstructorArgumentLocation(attribute, 0, attributeLocation, token);
                var projectorArgumentLocation = GetConstructorArgumentLocation(attribute, 1, attributeLocation, token);
                var statePropertyArgumentLocation = GetConstructorArgumentLocation(attribute, 2, attributeLocation, token);

                var stageNumber = GetConstructorIntArgument(attribute, 0, 0);
                var expectedStage = index + 1;

                if (stageNumber != expectedStage)
                {
                    diagnostics.Add(Diagnostic.Create(
                        DiagnosticDescriptors.InvalidChainedProjector,
                        stageArgumentLocation,
                        descriptorDisplay,
                        "stage " + stageNumber.ToString(CultureInfo.InvariantCulture)));
                }

                var projectorType = GetConstructorTypeArgument(attribute, 1);
                ObjectSpec? projectorTypeSpec = null;
                ObjectSpec? stageStateTypeSpec = null;
                INamedTypeSymbol? stageStateType = null;

                if (projectorType is null ||
                    projectorType.TypeKind is not (TypeKind.Class or TypeKind.Struct) ||
                    projectorType.IsGenericType ||
                    !compilation.IsSymbolAccessibleWithin(projectorType, targetType))
                {
                    diagnostics.Add(Diagnostic.Create(
                        DiagnosticDescriptors.InvalidChainedProjector,
                        projectorArgumentLocation,
                        descriptorDisplay,
                        projectorType?.ToDisplayString() ?? descriptorDisplay));
                }
                else
                {
                    var projectorInterfaces = projectorType.AllInterfaces
                        .Where(item => SymbolEqualityComparer.Default.Equals(item.OriginalDefinition, projectorInterface))
                        .ToImmutableArray();

                    if (projectorInterfaces.Length != 1 ||
                        projectorInterfaces[0].TypeArguments.Length != 1 ||
                        projectorInterfaces[0].TypeArguments[0] is not INamedTypeSymbol foundStateType ||
                        !compilation.IsSymbolAccessibleWithin(foundStateType, targetType))
                    {
                        diagnostics.Add(Diagnostic.Create(
                            DiagnosticDescriptors.InvalidChainedProjector,
                            projectorArgumentLocation,
                            descriptorDisplay,
                            projectorType.ToDisplayString()));
                    }
                    else
                    {
                        stageStateType = foundStateType;
                        stageStateTypeSpec = new ObjectSpec(foundStateType);
                        projectorTypeSpec = new ObjectSpec(projectorType);
                    }
                }

                var stateProperty = GetConstructorStringArgument(attribute, 2)?.Trim() ?? string.Empty;

                if (stateProperty.Length == 0)
                {
                    diagnostics.Add(Diagnostic.Create(
                        DiagnosticDescriptors.InvalidChainedProjector,
                        statePropertyArgumentLocation,
                        descriptorDisplay,
                        descriptorDisplay));
                }

                var statePropertyIsReferenceType = false;
                var statePropertyIsNullableValueType = false;

                if (stateProperty.Length > 0 && stateType is not null && stageStateType is not null)
                {
                    var property = FindProperty(stateType, stateProperty);

                    if (property is null ||
                        property.IsIndexer ||
                        property.IsStatic ||
                        property.GetMethod is null ||
                        property.GetMethod.DeclaredAccessibility != Accessibility.Public ||
                        property.SetMethod is null ||
                        property.SetMethod.DeclaredAccessibility != Accessibility.Public ||
                        !compilation.IsSymbolAccessibleWithin(property, targetType))
                    {
                        diagnostics.Add(Diagnostic.Create(
                            DiagnosticDescriptors.InvalidChainedProjector,
                            statePropertyArgumentLocation,
                            descriptorDisplay,
                            stateType.ToDisplayString() + "." + stateProperty));
                    }
                    else
                    {
                        if (!TypeMatches(property.Type, stageStateType))
                        {
                            diagnostics.Add(Diagnostic.Create(
                                DiagnosticDescriptors.InvalidChainedProjector,
                                statePropertyArgumentLocation,
                                descriptorDisplay,
                                stateType.ToDisplayString() + "." + stateProperty));
                        }

                        statePropertyIsNullableValueType = IsNullableValueType(property.Type);
                        statePropertyIsReferenceType = property.Type.IsReferenceType;
                    }

                    if (!seenProperties.Add(stateProperty))
                    {
                        diagnostics.Add(Diagnostic.Create(
                            DiagnosticDescriptors.InvalidChainedProjector,
                            statePropertyArgumentLocation,
                            descriptorDisplay,
                            stateType.ToDisplayString() + "." + stateProperty));
                    }
                }

                result.Add(new RawStage(
                    Stage: stageNumber > 0 ? stageNumber : expectedStage,
                    ActualStage: stageNumber,
                    ProjectorType: projectorTypeSpec is not null && stageStateType is not null ? projectorType : null,
                    ProjectorTypeSpec: projectorTypeSpec,
                    StageStateType: stageStateType,
                    StageStateTypeSpec: stageStateTypeSpec,
                    StateProperty: stateProperty.Length > 0 ? stateProperty : null,
                    StatePropertyIsReferenceType: statePropertyIsReferenceType,
                    StatePropertyIsNullableValueType: statePropertyIsNullableValueType,
                    AttributeLocation: attributeLocation));
            }

            return result.ToImmutable();
        }

        static ImmutableArray<RawTagSource> ParseTagSources(
            INamedTypeSymbol targetType,
            ImmutableArray<RawStage> rawStages,
            Dictionary<int, RawStage> declaredStages,
            Dictionary<INamedTypeSymbol, StageQueryDefinition> queryDefinitions,
            INamedTypeSymbol chainStageTagAttribute,
            INamedTypeSymbol queryEventTypesAttribute,
            INamedTypeSymbol queryTagsAttribute,
            INamedTypeSymbol queryTagParametersAttribute,
            string descriptorDisplay,
            ImmutableArray<Diagnostic>.Builder diagnostics,
            CancellationToken token)
        {
            var tagAttributes = targetType.GetAttributes()
                .Where(attribute => SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, chainStageTagAttribute))
                .ToImmutableArray();
            var result = ImmutableArray.CreateBuilder<RawTagSource>(tagAttributes.Length);
            var seen = new HashSet<(int Stage, string TagParameter)>();

            foreach (var attribute in tagAttributes)
            {
                token.ThrowIfCancellationRequested();

                var attributeLocation = GetAttributeLocation(attribute, token);
                var stageArgumentLocation = GetConstructorArgumentLocation(attribute, 0, attributeLocation, token);
                var tagParameterArgumentLocation = GetConstructorArgumentLocation(attribute, 1, attributeLocation, token);
                var fromStageLocation = GetNamedArgumentLocation(attribute, Constants.FromStageProperty, attributeLocation, token);
                var fromStateLocation = GetNamedArgumentLocation(attribute, Constants.FromStateProperty, attributeLocation, token);
                var fromLocation = GetNamedArgumentLocation(attribute, Constants.FromProperty, attributeLocation, token);

                var stage = GetConstructorIntArgument(attribute, 0, 0);
                var tagParameter = (GetConstructorStringArgument(attribute, 1) ?? string.Empty).Trim();
                var fromStage = GetNamedIntArgument(attribute, Constants.FromStageProperty, 0);
                var rawFromState = GetNamedStringArgument(attribute, Constants.FromStateProperty);
                var fromState = string.IsNullOrWhiteSpace(rawFromState) ? null : rawFromState!.Trim();
                var rawFrom = GetNamedStringArgument(attribute, Constants.FromProperty);
                var from = string.IsNullOrWhiteSpace(rawFrom) ? null : rawFrom!.Trim();
                var stageDisplay = stage.ToString(CultureInfo.InvariantCulture);

                if (tagParameter.Length == 0 || !TagNameValidation.IsValidTagName(tagParameter))
                {
                    diagnostics.Add(Diagnostic.Create(
                        DiagnosticDescriptors.InvalidChainStageTag,
                        tagParameterArgumentLocation,
                        descriptorDisplay,
                        stageDisplay,
                        tagParameter));
                    continue;
                }

                if (!declaredStages.TryGetValue(stage, out var declaredStage))
                {
                    diagnostics.Add(Diagnostic.Create(
                        DiagnosticDescriptors.InvalidChainStageTag,
                        stageArgumentLocation,
                        descriptorDisplay,
                        stageDisplay,
                        tagParameter));
                    continue;
                }

                if (declaredStage.ProjectorType is null || declaredStage.StageStateType is null)
                {
                    continue;
                }

                if (!queryDefinitions.TryGetValue(declaredStage.ProjectorType, out var definition))
                {
                    definition = ReadStageQueryDefinition(
                        declaredStage.ProjectorType,
                        queryEventTypesAttribute,
                        queryTagsAttribute,
                        queryTagParametersAttribute);
                }

                if (!definition.TagParameters.Contains(tagParameter, StringComparer.Ordinal))
                {
                    diagnostics.Add(Diagnostic.Create(
                        DiagnosticDescriptors.InvalidChainStageTag,
                        tagParameterArgumentLocation,
                        descriptorDisplay,
                        stageDisplay,
                        tagParameter));
                    continue;
                }

                if (!seen.Add((stage, tagParameter)))
                {
                    diagnostics.Add(Diagnostic.Create(
                        DiagnosticDescriptors.InvalidChainStageTag,
                        tagParameterArgumentLocation,
                        descriptorDisplay,
                        stageDisplay,
                        tagParameter));
                    continue;
                }

                if (fromStage != 0)
                {
                    if (fromStage < 0 ||
                        !declaredStages.TryGetValue(fromStage, out var sourceStage) ||
                        sourceStage.ActualStage != fromStage ||
                        sourceStage.Stage >= declaredStage.Stage ||
                        sourceStage.Stage <= 0)
                    {
                        diagnostics.Add(Diagnostic.Create(
                            DiagnosticDescriptors.InvalidChainStageTag,
                            fromStageLocation,
                            descriptorDisplay,
                            stageDisplay,
                            tagParameter));
                        continue;
                    }

                    if (fromState is null)
                    {
                        diagnostics.Add(Diagnostic.Create(
                            DiagnosticDescriptors.InvalidChainStageTag,
                            fromStageLocation,
                            descriptorDisplay,
                            stageDisplay,
                            tagParameter));
                        continue;
                    }

                    if (from is not null)
                    {
                        diagnostics.Add(Diagnostic.Create(
                            DiagnosticDescriptors.InvalidChainStageTag,
                            fromLocation,
                            descriptorDisplay,
                            stageDisplay,
                            tagParameter));
                        continue;
                    }

                    var sourceStateType = sourceStage.StageStateType;
                    var sourceProperty = sourceStateType is null ? null : FindProperty(sourceStateType, fromState);

                    if (sourceProperty is null ||
                        sourceProperty.IsIndexer ||
                        sourceProperty.IsStatic ||
                        sourceProperty.GetMethod is null ||
                        sourceProperty.GetMethod.DeclaredAccessibility != Accessibility.Public)
                    {
                        diagnostics.Add(Diagnostic.Create(
                            DiagnosticDescriptors.InvalidChainStageTag,
                            fromStateLocation,
                            descriptorDisplay,
                            stageDisplay,
                            tagParameter));
                        continue;
                    }

                    if (!TryAnalyzeValueType(sourceProperty.Type, out var valueType))
                    {
                        diagnostics.Add(Diagnostic.Create(
                            DiagnosticDescriptors.InvalidChainStageTag,
                            fromStateLocation,
                            descriptorDisplay,
                            stageDisplay,
                            tagParameter));
                        continue;
                    }

                    result.Add(new RawTagSource(
                        Stage: declaredStage.Stage,
                        FromStateLocation: fromStateLocation,
                        Model: new ChainTagSourceModel(
                            TagParameter: tagParameter,
                            Kind: valueType.IsCollection ? ChainTagSourceKind.DerivedCollection : ChainTagSourceKind.DerivedScalar,
                            CommandTagName: null,
                            FromStage: fromStage,
                            FromStageStateProperty: sourceStage.StateProperty,
                            FromStateProperty: fromState,
                            ValueType: valueType)));
                    continue;
                }

                if (fromState is not null)
                {
                    diagnostics.Add(Diagnostic.Create(
                        DiagnosticDescriptors.InvalidChainStageTag,
                        fromStateLocation,
                        descriptorDisplay,
                        stageDisplay,
                        tagParameter));
                    continue;
                }

                if (from is not null && !TagNameValidation.IsValidTagName(from))
                {
                    diagnostics.Add(Diagnostic.Create(
                        DiagnosticDescriptors.InvalidChainStageTag,
                        fromLocation,
                        descriptorDisplay,
                        stageDisplay,
                        tagParameter));
                    continue;
                }

                result.Add(new RawTagSource(
                    Stage: declaredStage.Stage,
                    FromStateLocation: attributeLocation,
                    Model: new ChainTagSourceModel(
                        TagParameter: tagParameter,
                        Kind: ChainTagSourceKind.Command,
                        CommandTagName: from ?? tagParameter,
                        FromStage: 0,
                        FromStageStateProperty: null,
                        FromStateProperty: null,
                        ValueType: new ChainValueTypeInfo(false, false, false, false, false, false))));
            }

            foreach (var stage in rawStages)
            {
                token.ThrowIfCancellationRequested();

                if (stage.ProjectorType is null ||
                    stage.StageStateType is null ||
                    stage.StateProperty is null ||
                    stage.ActualStage <= 0)
                {
                    continue;
                }

                if (!queryDefinitions.TryGetValue(stage.ProjectorType, out var definition))
                {
                    continue;
                }

                var stageSources = result
                    .Where(source => source.Stage == stage.ActualStage)
                    .ToImmutableArray();

                foreach (var parameter in definition.TagParameters)
                {
                    if (!seen.Contains((stage.ActualStage, parameter)))
                    {
                        diagnostics.Add(Diagnostic.Create(
                            DiagnosticDescriptors.InvalidChainStageTag,
                            stage.AttributeLocation,
                            descriptorDisplay,
                            stage.ActualStage.ToString(CultureInfo.InvariantCulture),
                            parameter));
                    }
                }

                foreach (var item in definition.Items)
                {
                    if (item.TagParameters.Length <= 1)
                    {
                        continue;
                    }

                    foreach (var parameter in item.TagParameters)
                    {
                        var source = stageSources.FirstOrDefault(candidate =>
                            string.Equals(candidate.Model.TagParameter, parameter, StringComparison.Ordinal));

                        if (source is null || source.Model.Kind != ChainTagSourceKind.DerivedCollection)
                        {
                            continue;
                        }

                        diagnostics.Add(Diagnostic.Create(
                            DiagnosticDescriptors.InvalidChainStageTag,
                            source.FromStateLocation,
                            descriptorDisplay,
                            stage.ActualStage.ToString(CultureInfo.InvariantCulture),
                            parameter));
                    }
                }
            }

            return result.ToImmutable();
        }

        static void ValidateDuplicateEventTypes(
            ImmutableArray<RawStage> rawStages,
            Dictionary<INamedTypeSymbol, StageQueryDefinition> queryDefinitions,
            string descriptorDisplay,
            ImmutableArray<Diagnostic>.Builder diagnostics,
            CancellationToken token)
        {
            var owners = new Dictionary<string, RawStage>(StringComparer.Ordinal);
            var wildcardStages = new List<RawStage>();

            foreach (var stage in rawStages)
            {
                token.ThrowIfCancellationRequested();

                if (stage.ProjectorType is null || stage.ActualStage <= 0)
                {
                    continue;
                }

                if (!queryDefinitions.TryGetValue(stage.ProjectorType, out var definition))
                {
                    continue;
                }

                if (definition.AllowsAnyEventType)
                {
                    wildcardStages.Add(stage);
                }

                foreach (var eventType in definition.EventTypes)
                {
                    if (owners.TryGetValue(eventType, out var existing))
                    {
                        diagnostics.Add(Diagnostic.Create(
                            DiagnosticDescriptors.DuplicateChainStageEventType,
                            stage.AttributeLocation,
                            eventType,
                            existing.ActualStage.ToString(CultureInfo.InvariantCulture),
                            stage.ActualStage.ToString(CultureInfo.InvariantCulture),
                            descriptorDisplay));
                    }
                    else
                    {
                        owners.Add(eventType, stage);
                    }
                }
            }

            if (wildcardStages.Count > 1)
            {
                foreach (var stage in wildcardStages.Skip(1))
                {
                    diagnostics.Add(Diagnostic.Create(
                        DiagnosticDescriptors.DuplicateChainStageEventType,
                        stage.AttributeLocation,
                        "*",
                        wildcardStages[0].ActualStage.ToString(CultureInfo.InvariantCulture),
                        stage.ActualStage.ToString(CultureInfo.InvariantCulture),
                        descriptorDisplay));
                }
            }

            if (wildcardStages.Count == 1 && rawStages.Count(stage => stage.ActualStage > 0) > 1)
            {
                var wildcard = wildcardStages[0];

                foreach (var stage in rawStages)
                {
                    if (stage.ActualStage <= 0 || stage.ActualStage == wildcard.ActualStage)
                    {
                        continue;
                    }

                    diagnostics.Add(Diagnostic.Create(
                        DiagnosticDescriptors.DuplicateChainStageEventType,
                        stage.AttributeLocation,
                        "*",
                        wildcard.ActualStage.ToString(CultureInfo.InvariantCulture),
                        stage.ActualStage.ToString(CultureInfo.InvariantCulture),
                        descriptorDisplay));
                    break;
                }
            }
        }

        static StageQueryDefinition ReadStageQueryDefinition(
            INamedTypeSymbol projectorType,
            INamedTypeSymbol queryEventTypesAttribute,
            INamedTypeSymbol queryTagsAttribute,
            INamedTypeSymbol queryTagParametersAttribute)
        {
            var eventTypesByQuery = new Dictionary<int, List<string>>();
            var tagsByQuery = new Dictionary<int, List<string>>();
            var tagParametersByQuery = new Dictionary<int, List<string>>();
            var tagParameterOrder = new Dictionary<string, int>(StringComparer.Ordinal);

            foreach (var attribute in projectorType.GetAttributes())
            {
                if (attribute.AttributeClass is null)
                {
                    continue;
                }

                if (SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, queryEventTypesAttribute))
                {
                    var (queryId, values, hasValues) = ReadQueryValues(attribute);

                    if (values.Length == 0)
                    {
                        if (!hasValues && !eventTypesByQuery.ContainsKey(queryId))
                        {
                            eventTypesByQuery[queryId] = [];
                        }

                        continue;
                    }

                    if (!eventTypesByQuery.TryGetValue(queryId, out var list))
                    {
                        list = [];
                        eventTypesByQuery[queryId] = list;
                    }

                    list.AddRange(values);
                    continue;
                }

                if (SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, queryTagsAttribute))
                {
                    var (queryId, values, _) = ReadQueryValues(attribute);

                    if (values.Length == 0)
                    {
                        continue;
                    }

                    if (!tagsByQuery.TryGetValue(queryId, out var list))
                    {
                        list = [];
                        tagsByQuery[queryId] = list;
                    }

                    list.AddRange(values);
                    continue;
                }

                if (SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, queryTagParametersAttribute))
                {
                    var (queryId, values, _, _) = ReadQueryTagParameters(attribute);

                    if (values.Length == 0)
                    {
                        continue;
                    }

                    if (!tagParametersByQuery.TryGetValue(queryId, out var list))
                    {
                        list = [];
                        tagParametersByQuery[queryId] = list;
                    }

                    foreach (var value in values)
                    {
                        if (!tagParameterOrder.ContainsKey(value))
                        {
                            tagParameterOrder[value] = tagParameterOrder.Count;
                        }

                        list.Add(value);
                    }
                }
            }

            var queryIds = eventTypesByQuery.Keys
                .Concat(tagsByQuery.Keys)
                .Concat(tagParametersByQuery.Keys)
                .Distinct()
                .OrderBy(static id => id)
                .ToImmutableArray();

            var items = ImmutableArray.CreateBuilder<ChainQueryItemModel>(queryIds.Length);
            var allEventTypes = new List<string>();
            var allowsAnyEventType = false;

            foreach (var queryId in queryIds)
            {
                var eventTypes = eventTypesByQuery.TryGetValue(queryId, out var events)
                    ? Distinct(events)
                    : [];
                var fixedTags = tagsByQuery.TryGetValue(queryId, out var tags)
                    ? Distinct(tags)
                    : [];
                var parameters = tagParametersByQuery.TryGetValue(queryId, out var parameterValues)
                    ? Distinct(parameterValues)
                    : [];

                if (eventTypes.Length == 0)
                {
                    allowsAnyEventType = true;
                }

                foreach (var eventType in eventTypes)
                {
                    if (!allEventTypes.Contains(eventType, StringComparer.Ordinal))
                    {
                        allEventTypes.Add(eventType);
                    }
                }

                items.Add(new ChainQueryItemModel(
                    EventTypes: eventTypes,
                    FixedTags: fixedTags,
                    TagParameters: parameters,
                    IsFanOut: false));
            }

            var declaredTagParameters = tagParameterOrder.Keys
                .OrderBy(static name => name, StringComparer.Ordinal)
                .ToImmutableArray();

            return new StageQueryDefinition(
                TagParameters: declaredTagParameters,
                Items: items.ToImmutable(),
                EventTypes: [.. allEventTypes],
                AllowsAnyEventType: allowsAnyEventType);
        }

        static ImmutableArray<string> Distinct(IEnumerable<string> values)
        {
            var result = ImmutableArray.CreateBuilder<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);

            foreach (var value in values)
            {
                if (seen.Add(value))
                {
                    result.Add(value);
                }
            }

            return result.ToImmutable();
        }

        static (int QueryId, ImmutableArray<string> Values, bool HasValues) ReadQueryValues(AttributeData attribute)
        {
            if (attribute.ConstructorArguments.IsDefaultOrEmpty)
            {
                return (0, [], false);
            }

            var queryId = 0;
            var valuesConstant = attribute.ConstructorArguments[0];

            if (attribute.ConstructorArguments.Length > 1)
            {
                queryId = attribute.ConstructorArguments[0].Value is int id ? id : 0;
                valuesConstant = attribute.ConstructorArguments[1];
            }

            if (valuesConstant.Kind != TypedConstantKind.Array)
            {
                return (queryId, [], false);
            }

            var constants = valuesConstant.Values;

            if (constants.IsDefaultOrEmpty)
            {
                return (queryId, [], false);
            }

            var builder = ImmutableArray.CreateBuilder<string>(constants.Length);

            foreach (var constant in constants)
            {
                if (constant.IsNull || constant.Value is not string raw)
                {
                    continue;
                }

                var trimmed = raw.Trim();

                if (trimmed.Length > 0)
                {
                    builder.Add(trimmed);
                }
            }

            return (queryId, builder.ToImmutable(), true);
        }

        static (int QueryId, ImmutableArray<string> Values, string? From, bool HasValues) ReadQueryTagParameters(AttributeData attribute)
        {
            var (queryId, values, hasValues) = ReadQueryValues(attribute);
            string? from = null;

            foreach (var namedArgument in attribute.NamedArguments)
            {
                if (string.Equals(namedArgument.Key, Constants.FromProperty, StringComparison.Ordinal))
                {
                    if (namedArgument.Value.Value is string rawFrom)
                    {
                        var trimmed = rawFrom.Trim();

                        if (trimmed.Length > 0)
                        {
                            from = trimmed;
                        }
                    }

                    break;
                }
            }

            return (queryId, values, from, hasValues);
        }

        static bool TryAnalyzeValueType(ITypeSymbol type, out ChainValueTypeInfo info)
        {
            info = new ChainValueTypeInfo(false, false, false, false, false, false);

            if (type is IPointerTypeSymbol or IFunctionPointerTypeSymbol or ITypeParameterSymbol ||
                type.SpecialType is SpecialType.System_Void or SpecialType.System_Object ||
                type.TypeKind == TypeKind.Dynamic)
            {
                return false;
            }

            if (type is IArrayTypeSymbol arrayType)
            {
                if (arrayType.Rank != 1)
                {
                    return false;
                }

                if (!TryAnalyzeElementType(arrayType.ElementType, out var _, out var elementNullableValue, out var elementReference))
                {
                    return false;
                }

                return CreateCollectionInfo(type, isImmutableArray: false, elementNullableValue, elementReference, out info);
            }

            if (type is INamedTypeSymbol namedType)
            {
                if (namedType.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T && namedType.TypeArguments.Length == 1)
                {
                    var underlying = namedType.TypeArguments[0];

                    if (IsCollectionType(underlying) || !IsSupportedScalarType(underlying))
                    {
                        return false;
                    }

                    info = new ChainValueTypeInfo(
                        IsCollection: false,
                        ValueIsNullableValueType: true,
                        ValueIsReferenceType: false,
                        CollectionIsImmutableArray: false,
                        ElementIsNullableValueType: false,
                        ElementIsReferenceType: false);
                    return true;
                }

                if (namedType.SpecialType == SpecialType.System_String)
                {
                    info = new ChainValueTypeInfo(
                        IsCollection: false,
                        ValueIsNullableValueType: false,
                        ValueIsReferenceType: true,
                        CollectionIsImmutableArray: false,
                        ElementIsNullableValueType: false,
                        ElementIsReferenceType: false);
                    return true;
                }

                if (IsCollectionType(namedType, out var elementType))
                {
                    if (!TryAnalyzeElementType(elementType, out var _, out var elementNullableValue, out var elementReference))
                    {
                        return false;
                    }

                    var isImmutableArray = namedType.OriginalDefinition.MetadataName == "ImmutableArray`1" &&
                        namedType.OriginalDefinition.ContainingNamespace?.ToDisplayString() == "System.Collections.Immutable";

                    return CreateCollectionInfo(type, isImmutableArray, elementNullableValue, elementReference, out info);
                }

                if (namedType.TypeKind is TypeKind.Interface or TypeKind.Delegate or TypeKind.Error ||
                    !IsSupportedScalarType(namedType))
                {
                    return false;
                }

                info = new ChainValueTypeInfo(
                    IsCollection: false,
                    ValueIsNullableValueType: false,
                    ValueIsReferenceType: namedType.IsReferenceType,
                    CollectionIsImmutableArray: false,
                    ElementIsNullableValueType: false,
                    ElementIsReferenceType: false);
                return true;
            }

            return false;
        }

        static bool CreateCollectionInfo(
            ITypeSymbol originalType,
            bool isImmutableArray,
            bool elementNullableValue,
            bool elementReference,
            out ChainValueTypeInfo info)
        {
            var ownerNullableValue = IsNullableValueType(originalType);
            var ownerReference = originalType.IsReferenceType;

            info = new ChainValueTypeInfo(
                IsCollection: true,
                ValueIsNullableValueType: ownerNullableValue,
                ValueIsReferenceType: ownerReference,
                CollectionIsImmutableArray: isImmutableArray,
                ElementIsNullableValueType: elementNullableValue,
                ElementIsReferenceType: elementReference);
            return true;
        }

        static bool TryAnalyzeElementType(
            ITypeSymbol type,
            out ITypeSymbol scalarType,
            out bool nullableValue,
            out bool referenceType)
        {
            scalarType = type;
            nullableValue = false;
            referenceType = false;

            if (type is INamedTypeSymbol named &&
                named.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T &&
                named.TypeArguments.Length == 1)
            {
                var underlying = named.TypeArguments[0];

                if (IsCollectionType(underlying) || !IsSupportedScalarType(underlying))
                {
                    return false;
                }

                scalarType = underlying;
                nullableValue = true;
                return true;
            }

            if (IsCollectionType(type) || !IsSupportedScalarType(type))
            {
                return false;
            }

            referenceType = type.IsReferenceType;
            return true;
        }

        static bool IsCollectionType(ITypeSymbol type) => IsCollectionType(type, out _);

        static bool IsCollectionType(ITypeSymbol type, out ITypeSymbol elementType)
        {
            elementType = type;

            if (type is IArrayTypeSymbol arrayType)
            {
                elementType = arrayType.ElementType;
                return true;
            }

            if (type.SpecialType == SpecialType.System_String || IsNullableValueType(type))
            {
                return false;
            }

            if (type.SpecialType == SpecialType.System_Collections_IEnumerable)
            {
                return true;
            }

            if (type is INamedTypeSymbol self &&
                self.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T &&
                self.TypeArguments.Length == 1)
            {
                elementType = self.TypeArguments[0];
                return true;
            }

            foreach (var implementedInterface in type.AllInterfaces)
            {
                if (implementedInterface.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T &&
                    implementedInterface.TypeArguments.Length == 1)
                {
                    elementType = implementedInterface.TypeArguments[0];
                    return true;
                }
            }

            return false;
        }

        static bool IsSupportedScalarType(ITypeSymbol type)
        {
            if (type is IPointerTypeSymbol or IFunctionPointerTypeSymbol or ITypeParameterSymbol ||
                type.TypeKind is TypeKind.Dynamic or TypeKind.Delegate or TypeKind.Interface or TypeKind.Error)
            {
                return false;
            }

            if (type.SpecialType is SpecialType.System_Object or SpecialType.System_Void)
            {
                return false;
            }

            if (type is INamedTypeSymbol named && named.IsGenericType)
            {
                return false;
            }

            return type.TypeKind is TypeKind.Enum or TypeKind.Struct or TypeKind.Class;
        }

        static bool TypeMatches(ITypeSymbol propertyType, INamedTypeSymbol stageStateType)
        {
            if (SymbolEqualityComparer.Default.Equals(propertyType, stageStateType))
            {
                return true;
            }

            if (propertyType is INamedTypeSymbol named &&
                named.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T &&
                named.TypeArguments.Length == 1 &&
                SymbolEqualityComparer.Default.Equals(named.TypeArguments[0], stageStateType))
            {
                return true;
            }

            return false;
        }

        static bool IsNullableValueType(ITypeSymbol type) =>
            type is INamedTypeSymbol named &&
            named.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T &&
            named.TypeArguments.Length == 1;

        static IPropertySymbol? FindProperty(INamedTypeSymbol type, string name)
        {
            for (var current = type; current is not null; current = current.BaseType)
            {
                foreach (var member in current.GetMembers(name))
                {
                    if (member is IPropertySymbol property)
                    {
                        return property;
                    }
                }
            }

            return null;
        }

        static INamedTypeSymbol? GetConstructorTypeArgument(AttributeData attribute, int index)
        {
            if (attribute.ConstructorArguments.Length <= index)
            {
                return null;
            }

            var value = attribute.ConstructorArguments[index];

            if (value.Kind == TypedConstantKind.Type && value.Value is INamedTypeSymbol named)
            {
                return named;
            }

            return null;
        }

        static int GetConstructorIntArgument(AttributeData attribute, int index, int fallback) =>
            attribute.ConstructorArguments.Length > index &&
            attribute.ConstructorArguments[index].Value is int value
                ? value
                : fallback;

        static string? GetConstructorStringArgument(AttributeData attribute, int index) =>
            attribute.ConstructorArguments.Length > index &&
            attribute.ConstructorArguments[index].Value is string value
                ? value
                : null;

        static int GetNamedIntArgument(AttributeData attribute, string name, int fallback)
        {
            foreach (var argument in attribute.NamedArguments)
            {
                if (string.Equals(argument.Key, name, StringComparison.Ordinal) &&
                    argument.Value.Value is int value)
                {
                    return value;
                }
            }

            return fallback;
        }

        static string? GetNamedStringArgument(AttributeData attribute, string name)
        {
            foreach (var argument in attribute.NamedArguments)
            {
                if (string.Equals(argument.Key, name, StringComparison.Ordinal) &&
                    argument.Value.Value is string value)
                {
                    return value;
                }
            }

            return null;
        }

        internal static Location GetAttributeLocation(AttributeData attribute, CancellationToken token)
        {
            if (attribute.ApplicationSyntaxReference is { } reference)
            {
                var syntax = reference.GetSyntax(token);
                return syntax.GetLocation();
            }

            return Location.None;
        }

        static Location GetTypeLocation(INamedTypeSymbol type) =>
            type.Locations.FirstOrDefault(static location => location.IsInSource) ?? Location.None;

        static Location GetConstructorArgumentLocation(AttributeData attribute, int index, Location fallback, CancellationToken token)
        {
            if (attribute.ApplicationSyntaxReference?.GetSyntax(token) is AttributeSyntax syntax &&
                syntax.ArgumentList is { } argumentList)
            {
                var positionalIndex = 0;

                foreach (var argument in argumentList.Arguments)
                {
                    if (argument.NameEquals is not null || argument.NameColon is not null)
                    {
                        continue;
                    }

                    if (positionalIndex == index)
                    {
                        return argument.Expression.GetLocation();
                    }

                    positionalIndex++;
                }
            }

            return fallback;
        }

        static Location GetNamedArgumentLocation(AttributeData attribute, string name, Location fallback, CancellationToken token)
        {
            if (attribute.ApplicationSyntaxReference?.GetSyntax(token) is AttributeSyntax syntax &&
                syntax.ArgumentList is { } argumentList)
            {
                foreach (var argument in argumentList.Arguments)
                {
                    if (argument.NameEquals is not null &&
                        string.Equals(argument.NameEquals.Name.Identifier.ValueText, name, StringComparison.Ordinal))
                    {
                        return argument.Expression.GetLocation();
                    }
                }
            }

            return fallback;
        }

        internal sealed record StageQueryDefinition(
            ImmutableArray<string> TagParameters,
            ImmutableArray<ChainQueryItemModel> Items,
            ImmutableArray<string> EventTypes,
            bool AllowsAnyEventType);

        sealed record RawStage(
            int Stage,
            int ActualStage,
            INamedTypeSymbol? ProjectorType,
            ObjectSpec? ProjectorTypeSpec,
            INamedTypeSymbol? StageStateType,
            ObjectSpec? StageStateTypeSpec,
            string? StateProperty,
            bool StatePropertyIsReferenceType,
            bool StatePropertyIsNullableValueType,
            Location AttributeLocation);

        sealed record RawTagSource(
            int Stage,
            Location FromStateLocation,
            ChainTagSourceModel Model);
    }
}
