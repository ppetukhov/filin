---
name: gortex-filin-tests-5-dirs
description: "Work in the Filin/tests +5 dirs area — 232 symbols across 16 files (81% cohesion)"
---

# Filin/tests +5 dirs

232 symbols | 16 files | 81% cohesion

## When to Use

Use this skill when working on files in:
- `src/Filin.Abstractions/src/Exceptions/MediatorException.cs`
- `src/Filin.Abstractions/src/IMediator.cs`
- `src/Filin.Abstractions/src/Storage/IProjectionStore.cs`
- `src/Filin.Abstractions/src/Storage/Projection.cs`
- `src/Filin/src/CommandHandler.cs`
- `src/Filin/src/Internal/SaveProjectionBlock.cs`
- `src/Filin/src/Internal/StateManager.cs`
- `src/Filin/src/QueryHandler.cs`
- `src/Filin/tests/CommandHandlerAdditionalTests.cs`
- `src/Filin/tests/QueryHandlerAdditionalTests.cs`
- `src/Filin/tests/SaveProjectionBlockTests.cs`
- `src/Filin/tests/StateManagerTests.cs`
- `src/Filin/tests/StubAppendEventsBlock.cs`
- `src/Filin/tests/TestDomain.cs`
- `src/Filin/tests/TestSupport.cs`
- `src/Filin/tests/TypeManifestProviderTests.cs`

## Key Files

| File | Symbols |
|------|---------|
| `src/Filin.Abstractions/src/Exceptions/MediatorException.cs` | message, MediatorException.<init>, message, MediatorException, MediatorException.<init>, ... |
| `src/Filin.Abstractions/src/IMediator.cs` | QueryAsync, TProjection, query, TQuery, cancellationToken |
| `src/Filin.Abstractions/src/Storage/IProjectionStore.cs` | SaveAsync, projections, cancellationToken |
| `src/Filin.Abstractions/src/Storage/Projection.cs` | Timestamp, Position, Projection, Id, Payload |
| `src/Filin/src/CommandHandler.cs` | cancellationToken, command, exception, ExecuteAsync, TrySetException |
| `src/Filin/src/Internal/SaveProjectionBlock.cs` | Completion, projectionStore, logger, ex, Dispose, ... |
| `src/Filin/src/Internal/StateManager.cs` | UpdateCacheItem, projectionId, Dispose, cacheEntry, _inMemoryOnly |
| `src/Filin/src/QueryHandler.cs` | QueryAsync, query, cancellationToken |
| `src/Filin/tests/CommandHandlerAdditionalTests.cs` | ExecuteAsync_WhenAppendThrows_ShouldPropagateException, CommandHandlerAdditionalTests, CreateEvent, CreateSequencedEvent, ExecuteAsync_WhenAppendConflicts_ShouldRetryAndSucceed, ... |
| `src/Filin/tests/QueryHandlerAdditionalTests.cs` | projectionId, QueryAsync_WhenCachedStateHasNewerEvents_ShouldReturnUpdatedStateAndSaveIt, timestamp, QueryAsync_WithCanceledToken_ShouldCancelTask, WaitForCacheAsync, ... |
| `src/Filin/tests/SaveProjectionBlockTests.cs` | Send_TenProjections_ShouldSaveBatch, Send_SingleProjectionAndFireTimer_ShouldSaveSingleProjection, SaveBatch_WhenStoreThrows_ShouldLogAndContinueProcessing, Dispose_MultipleCalls_ShouldBeIdempotent, Send_WithoutProjectionStore_ShouldBeNoOp, ... |
| `src/Filin/tests/StateManagerTests.cs` | LoadState_WhenNoEventsAndNoProjection_ShouldReturnNullUnchangedState, LoadAsync, cache, LoadState_WithCanceledToken_ShouldCancelRequestWithoutLoadingState, LoadState_WhenEventStoreThrows_ShouldSetExceptionOnRequest, ... |
| `src/Filin/tests/StubAppendEventsBlock.cs` | exception, Fault, Complete |
| `src/Filin/tests/TestDomain.cs` | TCommand, Key, DelegateDeciderProxy, Key, Marker, ..., InMemoryOnly |
| `src/Filin/tests/TestSupport.cs` | cancellationToken, TimeProvider, SavedBatches, SaveAsync, Log, ... |
| `src/Filin/tests/TypeManifestProviderTests.cs` | options, Configure, Configure, options |

## Connected Communities

- **Filin/tests +3 dirs · Set** (6 cross-edges)
- **tests/Integration +8 dirs** (1 cross-edges)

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
analyze(operation:"communities", id:"community-298")
explore(operation:"context", task:"understand Filin/tests +5 dirs", format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
