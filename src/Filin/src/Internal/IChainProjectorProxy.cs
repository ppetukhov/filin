namespace Filin.Internal;

/// <summary>
/// Provides the runtime operations required to load state through a chained projector.
/// </summary>
interface IChainProjectorProxy<TState>
    where TState : notnull
{
    /// <summary>
    /// Gets a value indicating whether the underlying projector is a chained projector.
    /// </summary>
    bool IsChained { get; }

    /// <summary>
    /// Gets the number of declared chain stages.
    /// </summary>
    int StageCount { get; }

    /// <summary>
    /// Builds the current query for the specified one-based stage.
    /// </summary>
    DcbQuery GetStageQuery(int stage, Tags commandTags, TState? state);

    /// <summary>
    /// Projects the first event of a stage into a new stage state.
    /// </summary>
    object ProjectStageInitial(int stage, DcbEventSequenced domainEvent);

    /// <summary>
    /// Projects a subsequent event into an existing stage state.
    /// </summary>
    object ProjectStage(int stage, object state, DcbEventSequenced domainEvent);

    /// <summary>
    /// Composes nullable stage states into the composite state, or returns <see langword="null"/>
    /// when every stage state is empty.
    /// </summary>
    TState? ComposeState(object?[] stageStates);
}
