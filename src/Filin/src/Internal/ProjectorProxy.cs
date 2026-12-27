namespace Filin.Internal;

/// <inheritdoc cref="IProjectorProxy{TState}"/>
sealed class ProjectorProxy<TProjector, TState> : IProjectorProxy<TState>, IChainProjectorProxy<TState>
    where TProjector : IProjector<TState>
    where TState : notnull
{
    /// <inheritdoc/>
    public bool IsChained => ChainProjectorProxy<TProjector, TState>.IsChainedDescriptor;

    /// <inheritdoc/>
    public int StageCount => IsChained ? ChainProjectorProxy<TProjector, TState>.Instance.StageCount : 0;

    /// <inheritdoc/>
    public ProjectorId ProjectorId => TProjector.ProjectorId;

    /// <inheritdoc/>
    public bool InMemoryOnly => TProjector.InMemoryOnly;

    /// <inheritdoc/>
    public DcbQuery GetQuery(Tags tags) => TProjector.GetQuery(tags);

    /// <inheritdoc/>
    public ProjectionId GetProjectionId(Tags tags) => TProjector.GetProjectionId(tags);

    /// <inheritdoc/>
    public TState Project(DcbEventSequenced domainEvent) => TProjector.Project(domainEvent);

    /// <inheritdoc/>
    public TState Project(TState state, DcbEventSequenced domainEvent) => TProjector.Project(domainEvent, state);

    DcbQuery IChainProjectorProxy<TState>.GetStageQuery(int stage, Tags commandTags, TState? state) =>
        ChainProjectorProxy<TProjector, TState>.Instance.GetStageQuery(stage, commandTags, state);

    object IChainProjectorProxy<TState>.ProjectStageInitial(int stage, DcbEventSequenced domainEvent) =>
        ChainProjectorProxy<TProjector, TState>.Instance.ProjectStageInitial(stage, domainEvent);

    object IChainProjectorProxy<TState>.ProjectStage(int stage, object state, DcbEventSequenced domainEvent) =>
        ChainProjectorProxy<TProjector, TState>.Instance.ProjectStage(stage, state, domainEvent);

    TState? IChainProjectorProxy<TState>.ComposeState(object?[] stageStates) =>
        ChainProjectorProxy<TProjector, TState>.Instance.ComposeState(stageStates);
}
