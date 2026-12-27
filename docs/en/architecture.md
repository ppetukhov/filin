# Architecture

[English](architecture.md) | [Русский](../ru/architecture.md)

Filin is an Event Sourcing framework centered on **Dynamic Consistency Boundaries (DCB)**. Instead of fixed aggregate roots, a command declares the tags that define its consistency boundary, and the framework loads only the events matching those tags.

## Key concepts

- **Event type and tags**: every event has a stable type name (`[EventType]`) and a set of tags (`[EventTag]`). The tags are indexed and used to build queries and optimistic-concurrency conditions.
- **Global order**: the PostgreSQL event store assigns every appended event a strictly monotonic global position. The single global sequence provides total ordering; tag and type indexes are derived from the log.
- **Commands**: `ICommand<TState>` declares the decision state type and provides tag parameters. The source generator emits `GetTags()` for `partial` commands.
- **Deciders**: `IDecider<TCommand, TState>` contains pure invariant validation. `Decide(command)` handles the "no events yet" case; `Decide(command, state)` handles an existing projection.
- **Projectors**: `IProjector<TState>` declares query metadata (`[Projector]`, `[QueryEventTypes]`, `[QueryTagParameters]`, optionally `From`) and folds events into state. `[Projector(..., InMemoryOnly = true)]` opts a projection out of `IProjectionStore` persistence and is exposed as the generated static `IProjector<TState>.InMemoryOnly` property alongside `ProjectorId`.
- **Chained projectors**: `IChainedProjector<TState> : IProjector<TState>` composes independent stage projectors declared with `[ChainedProjector]`, `[ChainStage]` and `[ChainStageTag]`. Later stage query tags can be derived from earlier stage state. See [Chained Reads](chained-reads.md) for the full contract, glossary and limitations.
- **Checkpoint reads**: `IEventStore.ReadWithCheckpointAsync(query, after, cancellationToken)` returns a materialized `ReadResult(Events, Checkpoint)` where the checkpoint is the global store head captured from the same consistent snapshot. Chained reads use it to detect early conflicts and to build append conditions.
- **Queries**: `IQuery<TProjection>` uses the same projection pipeline (including chained projectors) without running a decider or appending events.

## Command lifecycle

```mermaid
sequenceDiagram
  autonumber
  actor Client
  participant Med as IMediator
  participant Store as IProjectionStore
  participant Proj as Projector
  participant Dec as Decider
  participant EventStore as IEventStore

  Client->>Med: ExecuteAsync(command)
  loop Retry on concurrency conflict (max 10 attempts)
    Med->>Proj: GetQuery(tags) / GetProjectionId(tags)
    Proj-->>Med: DcbQuery + ProjectionId
    Med->>Store: LoadAsync(projectionId)
    alt Snapshot found
      Store-->>Med: Projection + position
      Med->>EventStore: ReadAsync(query, position)
      EventStore-->>Med: New events
      Med->>Proj: Project(existingState, events)
    else No snapshot
      Store-->>Med: null
      Med->>EventStore: ReadAsync(query, default position)
      EventStore-->>Med: Matching events
      Med->>Proj: Project(events)
    end
    Med->>Dec: Decide(command) or Decide(command, state)
    alt Domain invariant fails
      Dec-->>Med: DecideResult failure
      Med-->>Client: ExecuteResult with IsSuccess = false
    else Success
      Dec-->>Med: One or more DcbEvent items
      Med->>EventStore: AppendAsync(events, AppendCondition(query, position))
      alt Concurrency conflict
        EventStore-->>Med: Conflict
        Note over Med: Reload state and retry, after 10 conflicts throws MediatorException
      else Appended
        EventStore-->>Med: New global positions
        Med->>Proj: Project(state, appended events)
        Med->>Med: Update in-memory projection cache
        Med-->>Client: ExecuteResult with new state
        Med-->>Store: SaveAsync (batched in background)
      end
    end
  end
```

Important implementation details:

- **Conflict retries are bounded.** `CommandHandler` retries up to `MAX_CONFLICTS_COUNT = 10` conflicts. Further conflicts throw `MediatorException("Too many conflicts")`.
- **Projection persistence is asynchronous and batched.** After a successful append the mediator evolves the projection and updates the in-memory `LRUCache` immediately. `SaveProjectionBlock` batches projections (batch size 10 or a flush every 5 seconds) and calls `IProjectionStore.SaveAsync`. Failures are logged through `Filin.SaveProjectionBlock` and are not returned to the command caller; the projection can always be rebuilt from the event log.
- **In-memory projectors skip `IProjectionStore`.** With `InMemoryOnly = true` on `[Projector]`, `StateManager` never calls `LoadAsync` or `SaveAsync` for that projection: cache misses rebuild state from the event log and updates stay in the in-memory `LRUCache`. Existing rows in the projection store are ignored (not deleted), and `ClearAsync` is not invoked by the core. If every projector is in-memory, `IProjectionStore` and `AddProjectionStoreAdoNet()` can be omitted.
- **Domain errors are results, not exceptions.** Invariant violations return `ExecuteResult<TState>` with `IsFailure = true`. Infrastructure failures (event store, projection store, projector, mediator) are exceptions. A decider exception is captured by the pipeline and surfaces as a failed task.
- **Decider fallback.** When no state exists, only `Decide(command)` is invoked. Once state exists, only `Decide(command, state)` is invoked.

### Chained command lifecycle

A chained command starts with command-sourced root stages and derives additional stage queries from the composite state until no stage query adds new query items:

```mermaid
sequenceDiagram
  autonumber
  actor Client
  participant Med as IMediator
  participant SM as StateManager
  participant Proj as Chained Projector
  participant EventStore as IEventStore
  participant Dec as Decider

  Client->>Med: ExecuteAsync(command)
  loop Retry on conflict (max 10 attempts)
    Med->>SM: LoadStateAsync(command tags)
    loop Until fixed point (max 32 expansion iterations)
      SM->>Proj: GetStageQuery(stage, command tags, composite state)
      SM->>EventStore: ReadWithCheckpointAsync(stage query, default)
      EventStore-->>SM: Materialized events + checkpoint
      SM->>SM: Capture first checkpoint / detect early conflict / merge buffer / reproject stage
    end
    alt Early conflict
      SM-->>Med: IsChainConflict (no state)
      Note over Med: Retry without decider or append
    else No early conflict
      SM-->>Med: Composite state + accumulated query + highWatermark
      Med->>Dec: Decide(command) or Decide(command, state)
      Dec-->>Med: Events or domain failure
      Med->>EventStore: AppendAsync(events, AppendCondition(accumulated query, highWatermark))
      EventStore-->>Med: Conflict or appended
    end
  end
```

Important implementation details for chains:

- **Chain state is never persisted or cached.** The chain path in `StateManager.LoadStateAsync` bypasses `LRUCache` and `IProjectionStore`. Generated chain descriptors always have `InMemoryOnly = true`. Stage projector events are always read through `ReadWithCheckpointAsync`; composite and stage chain state are not saved.
- **Per-stage buffers.** Each stage keeps its own monotonic buffer ordered by `EventPosition` and ignores duplicate positions within that stage. When a stage's accumulated query grows, the stage is re-read from the start of the log, new events are merged and deduplicated, and the stage state is reprojected from its full ordered buffer.
- **Accumulated query only grows.** Each attempt keeps the union of every query read by every stage and never drops items. The same query is used as `AppendCondition.FailIfEventsMatch`.
- **Fixed point and stage limit.** Loading stops when a full pass over all stages produces no new query items. If another pass is still needed after 32 expansion iterations, `MediatorException` is thrown (`Chained read exceeded the maximum stage limit of 32.`).
- **Early conflicts skip the decider.** The first read of a command attempt establishes `highWatermark = checkpoint`. Any later read returning an event with `Position > highWatermark` aborts the chain as an early conflict with no state; `CommandHandler` retries through the same bounded conflict loop (max 10 conflicts, `MediatorException("Too many conflicts")`) with fresh stage buffers. Early and append conflicts share the conflict counter.
- **Effective append condition.** Chained commands append with `FailIfEventsMatch = accumulatedQuery` and `After = highWatermark` for both single-event and multi-event appends. Non-chained commands keep `GetQuery(tags)` and `metadata.Position`.
- **Composite decider fallback.** Stage states are nullable. When every stage state is null the composite state is null and `Decide(command)` runs; otherwise `Decide(command, state)` receives the composite state with null sub-states for empty stages.
- **Derived stage resolution.** `GetStageQuery` returns an empty query when the composite state argument is null; when the composite state exists but its source stage state or nullable scalar is null (or a collection is empty), only query items affected by that missing value are omitted (independent items stay emitted, and the query is empty when no items remain). Fan-out emits one query item per collection value while still folding all matching events into one stage state, and generated items never drop required tags.

## Query lifecycle

```mermaid
sequenceDiagram
  autonumber
  actor Client
  participant Med as IMediator
  participant Store as IProjectionStore
  participant Proj as Projector
  participant EventStore as IEventStore

  Client->>Med: QueryAsync(query)
  Med->>Proj: GetQuery(tags) / GetProjectionId(tags)
  Med->>Store: LoadAsync(projectionId)
  alt Snapshot found
    Store-->>Med: Projection + position
    Med->>EventStore: ReadAsync(query, position)
    EventStore-->>Med: New events
    Med->>Proj: Project(existingState, events)
  else No snapshot
    Store-->>Med: null
    Med->>EventStore: ReadAsync(query, default position)
    EventStore-->>Med: Matching events
    Med->>Proj: Project(events)
  end
  Med-->>Store: SaveAsync (batched in background)
  Med-->>Client: Projection or null
```

Chained queries (`IQuery<TProjection>`) use the same chain loading loop through `StateManager`, including derived stages and fan-out, but they do not capture a high watermark, do not detect early conflicts, and never append. Query metadata position is the latest position among loaded stage events, and the composite state is `null` when no stage matched events.

## Consistency and deployment trade-offs

- **Single logical writer per bounded context**: Filin is designed for one logical writer (single node or active-passive). PostgreSQL serializes appends and optimistic-concurrency validation against the global log.
- **No horizontal write sharding**: if writes must be sharded across independent clusters, Filin is not the right fit; DCB relies on a single monotonic global order.
- **PostgreSQL is required for the provided stores**: `Filin.EventStore.Postgres` requires PostgreSQL with `pg_cron` for partition maintenance. `Filin.ProjectionStore.AdoNet` currently supports the `Npgsql` invariant (PostgreSQL) only.
- **Eventual projection snapshots**: snapshots are an optimization. Losing one or a failed background save only causes a slower replay from the event log next time.
- **Chained reads are multi-snapshot with one boundary**: each stage read and checkpoint read is consistent per snapshot, and the chain as a whole is validated by the accumulated query union with `After = highWatermark` plus early conflict detection on later reads. A concurrent event matching any read query after the first-read checkpoint either aborts the load early (no decider or append) or causes the append to conflict and retry. Chained state is replayed per attempt instead of loaded from snapshots, trading read cost for simple invalidation.
