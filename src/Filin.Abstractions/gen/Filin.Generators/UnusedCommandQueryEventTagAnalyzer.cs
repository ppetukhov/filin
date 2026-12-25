using System.Collections.Immutable;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Filin.Generators;

/// <summary>
/// Reports <c>[EventTag]</c> values on commands and queries that are not consumed by
/// <c>[QueryTagParameters]</c> of the corresponding projector.
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class UnusedCommandQueryEventTagAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        [DiagnosticDescriptors.UnusedCommandQueryEventTag];

    /// <inheritdoc/>
    public override void Initialize(AnalysisContext context)
    {
        if (context is null)
        {
            throw new ArgumentNullException(nameof(context));
        }

        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(static compilationContext =>
        {
            var compilation = compilationContext.Compilation;
            var eventTagAttribute = compilation.GetTypeByMetadataName(Constants.EventTagAttribute);
            var queryTagParametersAttribute = compilation.GetTypeByMetadataName(Constants.QueryTagParametersAttribute);
            var projectorInterface = compilation.GetTypeByMetadataName(Constants.IProjectorMetadataName);
            var commandInterface = compilation.GetTypeByMetadataName(Constants.ICommandMetadataName);
            var queryInterface = compilation.GetTypeByMetadataName(Constants.IQueryMetadataName);
            var generatedCodeAttribute = compilation.GetTypeByMetadataName("System.CodeDom.Compiler.GeneratedCodeAttribute");

            if (eventTagAttribute is null ||
                queryTagParametersAttribute is null ||
                projectorInterface is null ||
                commandInterface is null ||
                queryInterface is null)
            {
                return;
            }

            var projectorIndex = new Lazy<ProjectorTagIndex>(
                () => ProjectorTagIndex.Create(compilation, projectorInterface, queryTagParametersAttribute),
                LazyThreadSafetyMode.ExecutionAndPublication);
            var commandIndex = new Lazy<CommandQueryReferenceIndex>(
                () => CommandQueryReferenceIndex.Create(
                    compilation,
                    commandInterface,
                    queryInterface,
                    eventTagAttribute,
                    generatedCodeAttribute),
                LazyThreadSafetyMode.ExecutionAndPublication);

            compilationContext.RegisterSymbolAction(
                symbolContext => AnalyzeType(
                    symbolContext,
                    eventTagAttribute,
                    queryTagParametersAttribute,
                    projectorInterface,
                    commandInterface,
                    queryInterface,
                    projectorIndex,
                    commandIndex),
                SymbolKind.NamedType);
        });
    }

    static void AnalyzeType(
        SymbolAnalysisContext context,
        INamedTypeSymbol eventTagAttribute,
        INamedTypeSymbol queryTagParametersAttribute,
        INamedTypeSymbol projectorInterface,
        INamedTypeSymbol commandInterface,
        INamedTypeSymbol queryInterface,
        Lazy<ProjectorTagIndex> projectorIndex,
        Lazy<CommandQueryReferenceIndex> commandIndex)
    {
        if (context.Symbol is not INamedTypeSymbol targetType ||
            targetType.TypeKind is not (TypeKind.Class or TypeKind.Struct) ||
            targetType.DeclaringSyntaxReferences.IsDefaultOrEmpty)
        {
            return;
        }

        var stateTypes = CommandQueryEventTagAnalysis.GetStateTypes(targetType, commandInterface, queryInterface);

        if (stateTypes.IsDefaultOrEmpty)
        {
            AnalyzeProjector(
                context,
                targetType,
                queryTagParametersAttribute,
                projectorInterface,
                projectorIndex,
                commandIndex);
            return;
        }

        if (CommandQueryEventTagAnalysis.HasUserGetTagsMethod(targetType))
        {
            return;
        }

        var index = projectorIndex.Value;
        var sourceTags = new HashSet<string>(StringComparer.Ordinal);
        var projectorTypes = new List<INamedTypeSymbol>();
        var hasProjector = false;

        foreach (var stateType in stateTypes)
        {
            if (!index.TryGetSourceTags(stateType, out var projectorSourceTags))
            {
                continue;
            }

            hasProjector = true;

            foreach (var sourceTag in projectorSourceTags)
            {
                _ = sourceTags.Add(sourceTag);
            }

            if (index.GetPrimarySourceProjector(stateType) is { } primaryProjector &&
                !projectorTypes.Any(item => SymbolEqualityComparer.Default.Equals(item, primaryProjector)))
            {
                projectorTypes.Add(primaryProjector);
            }
        }

        if (!hasProjector)
        {
            return;
        }

        var projectorDisplay = projectorTypes.Count == 0
            ? DiagnosticFormatting.FormatQuotedList([])
            : string.Join(", ", projectorTypes.Select(static type => type.ToDisplayString()).OrderBy(static name => name, StringComparer.Ordinal));
        var usedTags = DiagnosticFormatting.FormatQuotedList(sourceTags);
        var additionalLocations = GetQueryTagParameterLocations(projectorTypes, queryTagParametersAttribute, context.CancellationToken);
        var seenAttributes = new HashSet<(SyntaxTree Tree, int Start, string Tag, bool IsDynamic)>();

        foreach (var attribute in EnumerateEventTagAttributes(targetType))
        {
            context.CancellationToken.ThrowIfCancellationRequested();

            if (!CommandQueryEventTagAnalysis.TryGetEventTagInfo(
                    attribute,
                    eventTagAttribute,
                    out var tag,
                    out var isDynamic,
                    out var location) ||
                location is null ||
                location.SourceTree is not { } tree ||
                !seenAttributes.Add((tree, location.SourceSpan.Start, tag, isDynamic)))
            {
                continue;
            }

            if (sourceTags.Any(sourceTag => CommandQueryEventTagAnalysis.IsTagUsed(tag, isDynamic, sourceTag)))
            {
                continue;
            }

            context.ReportDiagnostic(Diagnostic.Create(
                DiagnosticDescriptors.UnusedCommandQueryEventTag,
                location,
                additionalLocations,
                properties: null,
                tag,
                targetType.ToDisplayString(),
                projectorDisplay,
                usedTags));
        }
    }

    static void AnalyzeProjector(
        SymbolAnalysisContext context,
        INamedTypeSymbol projectorType,
        INamedTypeSymbol queryTagParametersAttribute,
        INamedTypeSymbol projectorInterface,
        Lazy<ProjectorTagIndex> projectorIndex,
        Lazy<CommandQueryReferenceIndex> commandIndex)
    {
        var stateTypes = CommandQueryEventTagAnalysis.GetProjectorStateTypes(projectorType, projectorInterface);

        if (stateTypes.IsDefaultOrEmpty)
        {
            return;
        }

        var projectors = projectorIndex.Value;
        var commands = commandIndex.Value;
        var location = projectorType.Locations.FirstOrDefault(static item => item.IsInSource);

        if (location is null)
        {
            return;
        }

        foreach (var stateType in stateTypes)
        {
            context.CancellationToken.ThrowIfCancellationRequested();

            if (!projectors.IsPrimarySourceProjector(stateType, projectorType) ||
                !projectors.TryGetSourceTags(stateType, out var sourceTags) ||
                !commands.TryGetCommands(stateType, out var stateCommands))
            {
                continue;
            }

            var projectorDisplay = projectorType.ToDisplayString();
            var usedTags = DiagnosticFormatting.FormatQuotedList(sourceTags);
            var additionalLocations = GetQueryTagParameterLocations(
                [projectorType],
                queryTagParametersAttribute,
                context.CancellationToken);

            foreach (var command in stateCommands)
            {
                foreach (var tag in command.Tags)
                {
                    if (sourceTags.Any(sourceTag =>
                            CommandQueryEventTagAnalysis.IsTagUsed(tag.Tag, tag.IsDynamic, sourceTag)))
                    {
                        continue;
                    }

                    var properties = ImmutableDictionary<string, string?>.Empty
                        .Add(CommandQueryEventTagAnalysis.TargetAssemblyNameProperty, command.Type.ContainingAssembly.Name)
                        .Add(CommandQueryEventTagAnalysis.TargetTypeMetadataNameProperty, CommandQueryEventTagAnalysis.GetMetadataFullName(command.Type))
                        .Add(CommandQueryEventTagAnalysis.EventTagProperty, tag.Tag)
                        .Add(CommandQueryEventTagAnalysis.EventTagIsDynamicProperty, tag.IsDynamic ? bool.TrueString : bool.FalseString);

                    context.ReportDiagnostic(Diagnostic.Create(
                        DiagnosticDescriptors.UnusedCommandQueryEventTag,
                        location,
                        additionalLocations,
                        properties,
                        tag.Tag,
                        command.Type.ToDisplayString() + " (" + command.Type.ContainingAssembly.Name + ")",
                        projectorDisplay,
                        usedTags));
                }
            }
        }
    }

    static ImmutableArray<Location> GetQueryTagParameterLocations(
        IEnumerable<INamedTypeSymbol> projectors,
        INamedTypeSymbol queryTagParametersAttribute,
        CancellationToken cancellationToken)
    {
        var locations = ImmutableArray.CreateBuilder<Location>();

        foreach (var projector in projectors)
        {
            foreach (var attribute in projector.GetAttributes())
            {
                if (!SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, queryTagParametersAttribute))
                {
                    continue;
                }

                var syntax = attribute.ApplicationSyntaxReference?.GetSyntax(cancellationToken);

                if (syntax is not null)
                {
                    locations.Add(syntax.GetLocation());
                }
            }
        }

        return locations.ToImmutable();
    }

    static IEnumerable<AttributeData> EnumerateEventTagAttributes(INamedTypeSymbol type)
    {
        foreach (var attribute in type.GetAttributes())
        {
            yield return attribute;
        }

        foreach (var member in type.GetMembers())
        {
            if (member is IPropertySymbol property)
            {
                foreach (var attribute in property.GetAttributes())
                {
                    yield return attribute;
                }
            }
            else if (member is IMethodSymbol { MethodKind: MethodKind.Constructor } constructor)
            {
                foreach (var parameter in constructor.Parameters)
                {
                    foreach (var attribute in parameter.GetAttributes())
                    {
                        yield return attribute;
                    }
                }
            }
        }
    }
}
