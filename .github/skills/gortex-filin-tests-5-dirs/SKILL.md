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

## How to Explore

```
analyze(operation:"communities", id:"community-298")
explore(operation:"context", task:"understand Filin/tests +5 dirs", format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
