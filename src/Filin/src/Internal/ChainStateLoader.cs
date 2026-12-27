using Filin.Storage;

namespace Filin.Internal;

/// <summary>
/// Executes chained stage reads for a single state load attempt.
/// </summary>
/// <remarks>
/// Cache/snapshot decision (safe v1 default): chain loads bypass the LRU cache and projection store;
/// composite chain state is never persisted or cached. Each stage keeps a monotonic event buffer ordered by
/// <see cref="EventPosition"/> with duplicate positions ignored within the stage.
/// </remarks>
static class ChainStateLoader<TState>
    where TState : notnull
{
    internal const int MaxChainStages = 32;

    public static async Task<LoadStateResponse<TState>> LoadAsync(
        IEventStore eventStore,
        IChainProjectorProxy<TState> projector,
        LoadStateRequest<TState> request)
    {
        var cancellationToken = request.CancellationToken;
        var commandTags = request.Tags;
        var stageCount = projector.StageCount;
        var stages = new StageRuntime[stageCount];

        for (var i = 0; i < stageCount; i++)
        {
            stages[i] = new StageRuntime(i + 1);
        }

        var accumulatedQuery = default(DcbQuery);
        var highWatermark = default(EventPosition);
        var hasWatermark = false;
        var iteration = 0;
        var pending = new List<PendingStage>(stageCount);

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var compositeState = ComposeState(projector, stages);
            pending.Clear();

            for (var i = 0; i < stageCount; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var stage = stages[i];
                var stageQuery = projector.GetStageQuery(stage.Stage, commandTags, compositeState);
                var mergedQuery = stage.AccumulatedQuery.Or(stageQuery);

                if (!mergedQuery.Equals(stage.AccumulatedQuery))
                {
                    pending.Add(new PendingStage(stage, mergedQuery));
                }
            }

            if (pending.Count == 0)
            {
                break;
            }

            if (iteration >= MaxChainStages)
            {
                throw new MediatorException($"Chained read exceeded the maximum stage limit of {MaxChainStages}.");
            }

            iteration++;

            foreach (var item in pending)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var stage = item.Stage;
                var query = item.Query;

                stage.AccumulatedQuery = query;
                accumulatedQuery = accumulatedQuery.Or(query);

                var readResult = await eventStore
                    .ReadWithCheckpointAsync(query, default, cancellationToken)
                    .ConfigureAwait(false);

                if (request.CheckChainConflicts)
                {
                    if (!hasWatermark)
                    {
                        highWatermark = readResult.Checkpoint;
                        hasWatermark = true;
                    }
                    else if (HasEventAfter(readResult.Events, highWatermark))
                    {
                        return new LoadStateResponse<TState>(default, default, request)
                        {
                            AccumulatedQuery = accumulatedQuery,
                            HighWatermark = highWatermark,
                            IsChainConflict = true
                        };
                    }
                }

                if (stage.Merge(readResult.Events))
                {
                    ReprojectStage(projector, stage);
                }
            }
        }

        cancellationToken.ThrowIfCancellationRequested();

        var finalState = ComposeState(projector, stages);
        var (latestPosition, latestTimestamp) = FindLatestEvent(stages);
        var metadataPosition = request.CheckChainConflicts
            ? hasWatermark ? highWatermark : default
            : latestPosition;

        var metadata = new StateMetadata(
            metadataPosition,
            latestTimestamp,
            finalState is null ? StateStatus.Unchanged : StateStatus.Created);

        return new LoadStateResponse<TState>(finalState, metadata, request)
        {
            AccumulatedQuery = accumulatedQuery,
            HighWatermark = request.CheckChainConflicts && hasWatermark ? highWatermark : null,
            IsChainConflict = false
        };
    }

    static TState? ComposeState(IChainProjectorProxy<TState> projector, StageRuntime[] stages)
    {
        var stageStates = new object?[stages.Length];

        for (var i = 0; i < stages.Length; i++)
        {
            stageStates[i] = stages[i].State;
        }

        return projector.ComposeState(stageStates);
    }

    static void ReprojectStage(IChainProjectorProxy<TState> projector, StageRuntime stage)
    {
        object? state = null;
        var isFirst = true;

        foreach (var @event in stage.Buffer.Values)
        {
            state = isFirst
                ? projector.ProjectStageInitial(stage.Stage, @event)
                : projector.ProjectStage(stage.Stage, state!, @event);
            isFirst = false;
        }

        stage.State = state;
    }

    static bool HasEventAfter(IReadOnlyList<DcbEventSequenced> events, EventPosition position)
    {
        for (var i = 0; i < events.Count; i++)
        {
            if (events[i].Position > position)
            {
                return true;
            }
        }

        return false;
    }

    static (EventPosition Position, DateTimeOffset Timestamp) FindLatestEvent(StageRuntime[] stages)
    {
        var position = default(EventPosition);
        var timestamp = default(DateTimeOffset);
        var found = false;

        foreach (var stage in stages)
        {
            foreach (var @event in stage.Buffer.Values)
            {
                if (!found || @event.Position > position)
                {
                    position = @event.Position;
                    timestamp = @event.Timestamp;
                    found = true;
                }
            }
        }

        return (position, timestamp);
    }

    sealed class StageRuntime(int stage)
    {
        public int Stage { get; } = stage;

        public DcbQuery AccumulatedQuery { get; set; }

        public SortedDictionary<ulong, DcbEventSequenced> Buffer { get; } = [];

        public object? State { get; set; }

        public bool Merge(IReadOnlyList<DcbEventSequenced> events)
        {
            var added = false;

            for (var i = 0; i < events.Count; i++)
            {
                var @event = events[i];

                if (Buffer.ContainsKey(@event.Position.Value))
                {
                    continue;
                }

                Buffer.Add(@event.Position.Value, @event);
                added = true;
            }

            return added;
        }
    }

    readonly record struct PendingStage(StageRuntime Stage, DcbQuery Query);
}
