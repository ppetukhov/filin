---
name: gortex-filin-tests-4-dirs
description: "Work in the Filin/tests +4 dirs area — 225 symbols across 15 files (81% cohesion)"
---

# Filin/tests +4 dirs

225 symbols | 15 files | 81% cohesion

## When to Use

Use this skill when working on files in:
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
| `src/Filin.Abstractions/src/IMediator.cs` | query, TQuery, cancellationToken, TProjection, QueryAsync |
| `src/Filin.Abstractions/src/Storage/IProjectionStore.cs` | SaveAsync, cancellationToken, projections |
| `src/Filin.Abstractions/src/Storage/Projection.cs` | Id, Timestamp, Projection, Position, Payload |
| `src/Filin/src/CommandHandler.cs` | TrySetException, cancellationToken, exception, ExecuteAsync, command |
| `src/Filin/src/Internal/SaveProjectionBlock.cs` | projections, OfferMessage, Dispose, SaveProjectionBlock.<init>, _disposed, ... |
| `src/Filin/src/Internal/StateManager.cs` | Dispose, projectionId, cacheEntry, UpdateCacheItem, _inMemoryOnly |
| `src/Filin/src/QueryHandler.cs` | query, QueryAsync, cancellationToken |
| `src/Filin/tests/CommandHandlerAdditionalTests.cs` | ExecuteAsync_WhenDeciderProducesMultipleEvents_ShouldUseBatchAppend, ExecuteAsync_WhenAppendThrows_ShouldPropagateException, ExecuteAsync_WhenProjectorThrowsWhileApplyingEvent_ShouldPropagateException, CommandHandlerAdditionalTests, ExecuteAsync_WithCanceledToken_ShouldCancelTask, ... |
| `src/Filin/tests/QueryHandlerAdditionalTests.cs` | QueryHandlerAdditionalTests, WaitForCacheAsync, predicate, projectionId, QueryAsync_WhenCachedStateHasNewerEvents_ShouldReturnUpdatedStateAndSaveIt, ... |
| `src/Filin/tests/SaveProjectionBlockTests.cs` | Send_WithoutProjectionStore_ShouldBeNoOp, SaveBatch_WhenStoreThrows_ShouldLogAndContinueProcessing, SaveProjectionBlockTests, index, Dispose_MultipleCalls_ShouldBeIdempotent, ... |
| `src/Filin/tests/StateManagerTests.cs` | projectionId, SaveStateBlock_WhenUpdated_ShouldUpdateCacheAndSaveProjection, LoadState_WhenNoEventsAndNoProjection_ShouldReturnNullUnchangedState, LoadAsync, LoadState_WithCachedProjection_ShouldReadEventsAfterProjectionPosition, ... |
| `src/Filin/tests/StubAppendEventsBlock.cs` | Fault, Complete, exception |
| `src/Filin/tests/TestDomain.cs` | EventCount, TestQuery, TCommand, Key, TestState, ..., InMemoryOnly |
| `src/Filin/tests/TestSupport.cs` | StateManagerHarness.<init>, state, projectNext, SaveException, ManualTimeProvider, ... |
| `src/Filin/tests/TypeManifestProviderTests.cs` | options, Configure, options, Configure |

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
analyze(operation:"communities", id:"community-304")
explore(operation:"context", task:"understand Filin/tests +4 dirs", format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
