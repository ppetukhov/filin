namespace Filin.Internal;

sealed record LoadStateResponse<TState>(TState? State, StateMetadata Metadata, LoadStateRequest<TState> LoadRequest)
    where TState : notnull
{
    /// <summary>
    /// Gets the accumulated union of all queries read during a chained load attempt, or <see langword="null"/> for non-chain loads.
    /// </summary>
    public DcbQuery? AccumulatedQuery { get; init; }

    /// <summary>
    /// Gets the first-read checkpoint high watermark for a conflict-aware chained load, or <see langword="null"/> otherwise.
    /// </summary>
    public EventPosition? HighWatermark { get; init; }

    /// <summary>
    /// Gets a value indicating whether a chained load detected an early conflict and must be retried without deciding or appending.
    /// </summary>
    public bool IsChainConflict { get; init; }
}
