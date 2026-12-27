---
name: gortex-tests-integration-8-dirs
description: "Work in the tests/Integration +8 dirs area — 112 symbols across 13 files (79% cohesion)"
---

# tests/Integration +8 dirs

112 symbols | 13 files | 79% cohesion

## When to Use

Use this skill when working on files in:
- `src/Filin.Abstractions/src/EventPosition.cs`
- `src/Filin.Abstractions/src/Storage/IProjectionStore.cs`
- `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/EventPositionTests.cs`
- `src/Filin.ProjectionStore.AdoNet/src/ProjectionStore.cs`
- `src/Filin.ProjectionStore.AdoNet/src/ProjectionStoreLogger.cs`
- `src/Filin.ProjectionStore.AdoNet/tests/Integration/ProjectionStorePostgresFixture.cs`
- `src/Filin.ProjectionStore.AdoNet/tests/Integration/ProjectionStorePostgresIntegrationTests.cs`
- `src/Filin.ProjectionStore.AdoNet/tests/Integration/ProjectionStoreTestHost.cs`
- `src/Filin.ProjectionStore.AdoNet/tests/Internal/ProjectionStoreTestContext.cs`
- `src/Filin.ProjectionStore.AdoNet/tests/Internal/TestDbParameterCollection.cs`
- `src/Filin.ProjectionStore.AdoNet/tests/ProjectionStoreTests.cs`
- `src/Filin/src/Internal/StateManager.cs`
- `src/Filin/tests/TestSupport.cs`

## Key Files

| File | Symbols |
|------|---------|
| `src/Filin.Abstractions/src/EventPosition.cs` | EventPosition, IsDefault, TryFormat, ToString, format, ... |
| `src/Filin.Abstractions/src/Storage/IProjectionStore.cs` | ClearAsync, SaveAsync, projectionId, position, cancellationToken, ... |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/EventPositionTests.cs` | EventPosition_ToString_Return_Number_With_Format_D, EventPosition_ToString_Return_Zero_When_IsDefault |
| `src/Filin.ProjectionStore.AdoNet/src/ProjectionStore.cs` | cancellationToken, LoadAsync, projectionId, projectionId, GetPayloadType |
| `src/Filin.ProjectionStore.AdoNet/src/ProjectionStoreLogger.cs` | StateReadError, ProjectionId, Exception, NoDeserializer, Exception, ... |
| `src/Filin.ProjectionStore.AdoNet/tests/Integration/ProjectionStorePostgresFixture.cs` | ResetAsync, cancellationToken |
| `src/Filin.ProjectionStore.AdoNet/tests/Integration/ProjectionStorePostgresIntegrationTests.cs` | cancellationToken, NewId, SaveBatch_InsertsUpdatesAndSkipsStaleItems, SaveAndLoad_IsolatesProjectionByProjectorAndKey, id, ... |
| `src/Filin.ProjectionStore.AdoNet/tests/Integration/ProjectionStoreTestHost.cs` | ProjectionStoreTestHost, fixture, StartAsync, Store, OtherProjector, ... |
| `src/Filin.ProjectionStore.AdoNet/tests/Internal/ProjectionStoreTestContext.cs` | key, CreateId, timestampUtc, payload, position, ... |
| `src/Filin.ProjectionStore.AdoNet/tests/Internal/TestDbParameterCollection.cs` | Clear |
| `src/Filin.ProjectionStore.AdoNet/tests/ProjectionStoreTests.cs` | Token, LoadAsync_WhenQueryFails_LogsAndRethrowsOriginalException, ClearAsyncWhenWriteFails_LogsAndRethrows, ProjectionStoreTests, LoadAsync_WhenProjectorTypeIsNotRegistered_ThrowsProjectionStoreException, ... |
| `src/Filin/src/Internal/StateManager.cs` | CacheItemFactory, projectionId, _inMemoryOnly |
| `src/Filin/tests/TestSupport.cs` | position, cancellationToken, cancellationToken, ClearAsync, projectionId, ... |

## Entry Points

- `src/Filin.ProjectionStore.AdoNet/tests/Integration/ProjectionStorePostgresIntegrationTests.cs::ProjectionStorePostgresIntegrationTests.SaveAndClear_RespectsPositionOrderingAndPayloadGuard`
- `src/Filin.ProjectionStore.AdoNet/tests/ProjectionStoreTests.cs::ProjectionStoreTests.LoadAsync_WhenProjectionExists_ReturnsProjectionAndCachesQueries`
- `src/Filin.ProjectionStore.AdoNet/tests/Integration/ProjectionStorePostgresIntegrationTests.cs::ProjectionStorePostgresIntegrationTests.SaveAndLoad_IsolatesProjectionByProjectorAndKey`

## Connected Communities

- **Filin.ProjectionStore.AdoNet/src** (10 cross-edges)
- **Filin.EventStore.Postgres/src +11 dirs** (6 cross-edges)
- **Filin.ProjectionStore.AdoNet/tests** (3 cross-edges)
- **src/Internal +11 dirs** (1 cross-edges)
- **Filin/tests +3 dirs · TestState** (1 cross-edges)

## InMemoryOnly Projectors

`[Projector("...", InMemoryOnly = true)]` opts a projection out of `IProjectionStore` persistence (issue #62):

- `ProjectorAttribute.InMemoryOnly` (default `false`) is parsed by `CodeGenerator.ProjectorIdParser`.
- `CodeGenerator.ProjectorIdEmitter` emits `static public bool InMemoryOnly { get; }` alongside `ProjectorId`.
- `IProjector<TState>.InMemoryOnly` is forwarded by `IProjectorProxy<TState>` / `ProjectorProxy<TProjector, TState>`.
- `StateManager<TState>` (`_inMemoryOnly`) skips `IProjectionStore.LoadAsync` and save calls while keeping `LRUCache` and event replay; existing stored rows are ignored and core `ClearAsync` is not invoked.
- If every projector is `InMemoryOnly`, `IProjectionStore` / `AddProjectionStoreAdoNet()` can be omitted.

### Choosing InMemoryOnly in Examples (issue #64)

All projections are derived from the event log; choose `InMemoryOnly` by cost, not by read-model vs decision-state role: mark one-shot/ephemeral projections or projections that receive only a few small events, where replaying them is cheaper than `IProjectionStore` load/save. Larger, long-lived, or unbounded projections stay persisted, and `AddProjectionStoreAdoNet()` remains registered in the playground and QuickStart.

Examples marked `InMemoryOnly = true`: `OrderViewProjector` (DynamicProductPrice); `CreateCourseStateProjector`, `RegisterStudentProjector` (Edu); `InvoiceViewProjector` (InvoiceNumber); `AddCopyStateProjector`, `MemberStatusStateProjector` (LibraryLoans); `OptInStateProjector`, `OptInViewProjector` (OptInToken); `OrderPlacementStateProjector`, `OrderViewProjector` (PreventRecordDuplication); `PlaceOrderStateProjector`, `ProductDelistStateProjector`, `ProductReviewStateProjector`, `ReviewViewProjector` (ProductReviews); `AccountStateProjector`, `AccountViewProjector`, `UsernameChangeStateProjector`, `UsernameStateProjector` (UniqueUsername); `CreateCourseProjector`, `RegisterStudentProjector` (QuickStart).

## Chained Reads (issue #66)

Chained reads let a command or query derive later query tags from state read earlier in the same attempt (see `docs/en/chained-reads.md` and `docs/ru/chained-reads.md`):

- Contracts in `src/Filin.Abstractions/src`: `IChainedProjector<TState> : IProjector<TState>`, `[ChainedProjector]` (`Name`/`Version` only, no public `InMemoryOnly`), `[ChainStage]`, `[ChainStageTag]` (`FromStage`/`FromState`/`From`), `ReadResult`, and `IEventStore.ReadWithCheckpointAsync`.
- Generator and analyzers in `src/Filin.Abstractions/gen/Filin.Generators`: `CodeGenerator.ChainParser.cs` and `CodeGenerator.ChainEmitter.cs` emit `Chains.g.cs` with `ChainStageCount`, `GetStageQuery(int, Tags, TState?)`, `GetQuery`, `GetProjectionId`, stage-dispatched `Project`, `InMemoryOnly => true`, and type-manifest registration. The composite state must be an accessible non-abstract class/record class with a public parameterless constructor (struct/record struct is `FILIN206`); `GetStageQuery` returns an empty query for a null composite state and otherwise omits only query items affected by a missing source state/nullable scalar/empty collection (empty when no items remain, independent items preserved). New diagnostics `FILIN206` (invalid chained projector declaration), `FILIN207` (invalid chain stage tag source), `FILIN208` (duplicate event type across stages); adapted `FILIN203`/`FILIN204`/`FILIN205`/`FILIN401`/`FILIN403`/`FILIN404`/`FILIN501` (command tags are consumed only by command-sourced `[ChainStageTag]` entries).
- Runtime in `src/Filin/src`: `ChainStateLoader<TState>` under `StateManager.LoadStateAsync` runs stages to a fixed point (max 32 expansion iterations -> `MediatorException`), keeps per-stage `EventPosition`-ordered deduplicated buffers, reprojects a stage from its full buffer when new events arrive, unions accumulated queries monotonically, captures the first-read checkpoint as `HighWatermark`, and flags later events with `Position > highWatermark` as early conflicts without state. Chain loads bypass `LRUCache` and `IProjectionStore`; composite and stage chain state are never persisted.
- `CommandHandler` appends chain commands with `AppendCondition(accumulatedQuery, highWatermark)` and retries early or append conflicts through the existing bounded conflict loop (max 10 conflicts, `MediatorException("Too many conflicts")`); non-chain behavior is unchanged. `QueryHandler` loads chained `IQuery<T>` without checkpoint conflict checks or append conditions.
- PostgreSQL in `src/Filin.EventStore.Postgres/src`: `EventStore.ReadWithCheckpointAsync` uses the `dcb_read_events_with_checkpoint` SQL functions (filtering variadic overload and blind overload) from one statement snapshot; keep the packaged `PostgreSQL-EventStore.sql` and `postgres/init/11_init_event_store.sql` in sync.
- Reference example: `playground/LibraryLoans` `RenewLoan(CopyId, Now, Days)` with command-sourced copy stage and member/book stages derived from `CopyLoanState.BorrowerId`/`BookId`; `docs/en/examples/LibraryLoans.md` and `docs/ru/examples/LibraryLoans.md` describe the final API.

## How to Explore

```
analyze(operation:"communities", id:"community-280")
explore(operation:"context", task:"understand tests/Integration +8 dirs", format:"gcx")
relations(operation:"usages", target:{symbol:"src/Filin.ProjectionStore.AdoNet/tests/Integration/ProjectionStorePostgresIntegrationTests.cs::ProjectionStorePostgresIntegrationTests.SaveAndClear_RespectsPositionOrderingAndPayloadGuard"}, format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
