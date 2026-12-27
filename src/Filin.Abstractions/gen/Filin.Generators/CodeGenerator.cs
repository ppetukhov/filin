using System.Collections.Immutable;

using Filin.Generators.Specs;

using Microsoft.CodeAnalysis;

namespace Filin.Generators;

#pragma warning disable RS1038
[Generator(LanguageNames.CSharp)]
#pragma warning restore RS1038
sealed partial class CodeGenerator : IIncrementalGenerator
{
    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
#if LAUNCH_DEBUGGER
        if (!System.Diagnostics.Debugger.IsAttached)
        {
            System.Diagnostics.Debugger.Launch();
        }
#endif
        var generationOptions = context.AnalyzerConfigOptionsProvider.Select(GenerationOptions.GetGenerationOptions);

        var typeDefsAndOptions = context.CompilationProvider.Select(static (x, _) => new TypeDefinitions(x)).Combine(generationOptions);

        var eventTypes = EventTypesParser.ParseEventTypes(context.SyntaxProvider).Collect();

        context.RegisterSourceOutput(eventTypes.Combine(typeDefsAndOptions), EmitEventTypes);

        var eventTags = EventTagsParser.ParseEventTags(context.SyntaxProvider).Collect();

        var tagTargets = TagTargetsParser.ParseTagTargets(context.SyntaxProvider);

        var tagsData = eventTags.Combine(tagTargets);

        context.RegisterImplementationSourceOutput(tagsData.Combine(typeDefsAndOptions), EmitEventTags);

        context.RegisterImplementationSourceOutput(eventTypes.Combine(tagsData).Combine(typeDefsAndOptions), EmitDcbEvents);

        var queries = QueryParser.ParseQueries(context.SyntaxProvider);

        context.RegisterImplementationSourceOutput(queries, EmitQueries);

        var projectorIds = ProjectorIdParser.ParseAllProjectorIds(context.SyntaxProvider);

        context.RegisterImplementationSourceOutput(projectorIds.Combine(typeDefsAndOptions), EmitProjectorIds);

        var missingPartialData = tagTargets
            .Combine(queries)
            .Combine(projectorIds)
            .Combine(typeDefsAndOptions.Select(static (x, _) => x.Item1));

        context.RegisterSourceOutput(missingPartialData, ReportMissingPartials);

        var deciders = DeciderParser.ParseDeciders(context.SyntaxProvider);

        context.RegisterImplementationSourceOutput(deciders.Collect().Combine(typeDefsAndOptions), EmitDeciders);

        var chains = ChainParser.ParseChainedProjectors(context.SyntaxProvider).Collect();

        context.RegisterSourceOutput(chains, ReportChainDiagnostics);
        context.RegisterImplementationSourceOutput(chains, EmitChains);
    }

    static void EmitChains(SourceProductionContext context, ImmutableArray<ChainDescriptor> chains)
    {
        new ChainEmitter().Emit(context, chains);
    }

    static void ReportChainDiagnostics(SourceProductionContext context, ImmutableArray<ChainDescriptor> chains)
    {
        foreach (var chain in chains)
        {
            context.CancellationToken.ThrowIfCancellationRequested();

            foreach (var diagnostic in chain.Diagnostics)
            {
                context.ReportDiagnostic(diagnostic);
            }
        }
    }

    void EmitEventTags(SourceProductionContext context, ((ImmutableArray<EventTag>, ImmutableArray<TagTarget>), (TypeDefinitions, GenerationOptions)) input)
    {
        var ((items, tagTargets), (typeDefinitions, options)) = input;

        if (!items.IsDefaultOrEmpty || !tagTargets.IsDefaultOrEmpty)
        {
            var emitter = new EventTagsEmitter(typeDefinitions, options);
            emitter.EmitEventTags(context, items, tagTargets);
        }
    }

    void EmitEventTypes(SourceProductionContext context, (ImmutableArray<EventType>, (TypeDefinitions, GenerationOptions)) input)
    {
        var (items, (typeDefinitions, options)) = input;

        if (!items.IsDefaultOrEmpty)
        {
            var emitter = new EventTypesEmitter(typeDefinitions, options);

            emitter.EmitEventTypes(context, items);
        }
    }

    void EmitDcbEvents(SourceProductionContext context, ((ImmutableArray<EventType>, (ImmutableArray<EventTag>, ImmutableArray<TagTarget>)), (TypeDefinitions, GenerationOptions)) input)
    {
        var ((items, (eventTags, tagTargets)), (_, options)) = input;

        if (!items.IsDefaultOrEmpty)
        {
            var emitter = new DcbEventEmitter(options);

            emitter.Emit(context, items, eventTags, tagTargets);
        }
    }

    static void EmitQueries(SourceProductionContext context, ImmutableArray<Query> items)
    {
        if (!items.IsDefaultOrEmpty)
        {
            QueryEmitter.EmitQueries(context, items);
        }
    }

    void EmitProjectorIds(SourceProductionContext context, (ImmutableArray<ProjectorId>, (TypeDefinitions, GenerationOptions)) input)
    {
        var (items, (typeDefinitions, options)) = input;

        if (!items.IsDefaultOrEmpty)
        {
            var emitter = new ProjectorIdEmitter(typeDefinitions, options);
            emitter.EmitProjectIds(context, items);
        }
    }

    void EmitDeciders(SourceProductionContext context, (ImmutableArray<Decider>, (TypeDefinitions, GenerationOptions)) input)
    {
        var (items, (typeDefinitions, options)) = input;

        if (!items.IsDefaultOrEmpty)
        {
            var emitter = new DeciderEmitter(typeDefinitions, options);
            emitter.EmitDeciders(context, items);
        }
    }

    static void ReportMissingPartials(
        SourceProductionContext context,
        (((ImmutableArray<TagTarget>, ImmutableArray<Query>), ImmutableArray<ProjectorId>), TypeDefinitions) input)
    {
        var (((tagTargets, queries), projectorIds), typeDefinitions) = input;

        MissingPartialReporter.Report(context, tagTargets, queries, projectorIds, typeDefinitions);
    }

    sealed record EventTagMember(string FieldName, ObjectSpec TargetType, string Tag, MemberSpec Member) : EventTag(FieldName: FieldName, TargetType: TargetType, Tag: Tag);

    record EventTag(string FieldName, ObjectSpec TargetType, string Tag);

    sealed record EventType(string FieldName, ObjectSpec TargetType, string EventTypeName, (string EventTypeName, uint Version) Raw);

    sealed record QueryItem(ImmutableArray<string> EventTypes, ImmutableArray<string> Tags);

    sealed record QueryParametrized(ObjectSpec TargetType, ImmutableArray<QueryItem> Items, ImmutableArray<TagParameter> TagParameters) : Query(TargetType, Items);

    record Query(ObjectSpec TargetType, ImmutableArray<QueryItem> Items);

    sealed record TagParameter(string TagParam, string? From, ImmutableArray<int> QueryItemIndex);

    sealed record ProjectorId(ObjectSpec TargetType, string Id, (string ProjectorName, uint Version) Raw, bool InMemoryOnly);

    sealed record Decider(ObjectSpec TargetType);
}
