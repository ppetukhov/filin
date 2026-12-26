# Architecture

[English](architecture.md) | [Русский](../ru/architecture.md)

Filin is an Event Sourcing framework centered on **Dynamic Consistency Boundaries (DCB)**. Instead of fixed aggregate roots, a command declares the tags that define its consistency boundary, and the framework loads only the events matching those tags.

## Key concepts

- **Event type and tags**: every event has a stable type name (`[EventType]`) and a set of tags (`[EventTag]`). The tags are indexed and used to build queries and optimistic-concurrency conditions.
- **Global order**: the PostgreSQL event store assigns every appended event a strictly monotonic global position. The single global sequence provides total ordering; tag and type indexes are derived from the log.
- **Commands**: `ICommand<TState>` declares the decision state type and provides tag parameters. The source generator emits `GetTags()` for `partial` commands.
- **Deciders**: `IDecider<TCommand, TState>` contains pure invariant validation. `Decide(command)` handles the "no events yet" case; `Decide(command, state)` handles an existing projection.
- **Projectors**: `IProjector<TState>` declares query metadata (`[Projector]`, `[QueryEventTypes]`, `[QueryTagParameters]`, optionally `From`) and folds events into state. `[Projector(..., InMemoryOnly = true)]` opts a projection out of `IProjectionStore` persistence and is exposed as the generated static `IProjector<TState>.InMemoryOnly` property alongside `ProjectorId`.
- **Queries**: `IQuery<TProjection>` uses the same projection pipeline without running a decider or appending events.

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

## Consistency and deployment trade-offs

- **Single logical writer per bounded context**: Filin is designed for one logical writer (single node or active-passive). PostgreSQL serializes appends and optimistic-concurrency validation against the global log.
- **No horizontal write sharding**: if writes must be sharded across independent clusters, Filin is not the right fit; DCB relies on a single monotonic global order.
- **PostgreSQL is required for the provided stores**: `Filin.EventStore.Postgres` requires PostgreSQL with `pg_cron` for partition maintenance. `Filin.ProjectionStore.AdoNet` currently supports the `Npgsql` invariant (PostgreSQL) only.
- **Eventual projection snapshots**: snapshots are an optimization. Losing one or a failed background save only causes a slower replay from the event log next time.
