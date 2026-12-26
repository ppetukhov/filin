---
name: gortex-filin-tests-3-dirs-teststate
description: "Work in the Filin/tests +3 dirs · TestState area — 185 symbols across 10 files (79% cohesion)"
---

# Filin/tests +3 dirs · TestState

185 symbols | 10 files | 79% cohesion

## When to Use

Use this skill when working on files in:
- `src/Filin.Abstractions/src/Exceptions/MediatorException.cs`
- `src/Filin/src/CommandHandler.cs`
- `src/Filin/src/Internal/LoadStateResponse.cs`
- `src/Filin/tests/CommandHandlerAdditionalTests.cs`
- `src/Filin/tests/SaveProjectionBlockTests.cs`
- `src/Filin/tests/StateManagerTests.cs`
- `src/Filin/tests/StubAppendEventsBlock.cs`
- `src/Filin/tests/TestDomain.cs`
- `src/Filin/tests/TestSupport.cs`
- `src/Filin/tests/TypeManifestProviderTests.cs`

## Key Files

| File | Symbols |
|------|---------|
| `src/Filin.Abstractions/src/Exceptions/MediatorException.cs` | MediatorException, MediatorException.<init>, MediatorException.<init>, innerException, message, ... |
| `src/Filin/src/CommandHandler.cs` | cancellationToken, command, ExecuteAsync |
| `src/Filin/src/Internal/LoadStateResponse.cs` | Metadata, State, TState, LoadRequest, LoadStateResponse |
| `src/Filin/tests/CommandHandlerAdditionalTests.cs` | ExecuteAsync_WhenDeciderProducesMultipleEvents_ShouldUseBatchAppend, ExecuteAsync_WithCanceledToken_ShouldCancelTask, ExecuteAsync_WhenAppendConflicts_ShouldRetryAndSucceed, ExecuteAsync_WhenAppendIsCanceled_ShouldCancelTask, ExecuteAsync_WhenDeciderThrows_ShouldPropagateExceptionWithoutAppending, ... |
| `src/Filin/tests/SaveProjectionBlockTests.cs` | NewProjection, Complete_WithPartialBatch_ShouldFlushBatch, SaveProjectionBlockTests, Send_WithoutProjectionStore_ShouldBeNoOp, index, ... |
| `src/Filin/tests/StateManagerTests.cs` | LoadState_WhenEventStoreThrows_ShouldSetExceptionOnRequest, LoadState_WithCanceledToken_ShouldCancelRequestWithoutLoadingState, LoadState_WithEvents_ShouldFoldEventsAndPopulateMetadata, StateManagerTests, query, ... |
| `src/Filin/tests/StubAppendEventsBlock.cs` | Complete, exception, Fault |
| `src/Filin/tests/TestDomain.cs` | TestState, Response, TCommand, _cancellationToken, TrySetException, ..., InMemoryOnly |
| `src/Filin/tests/TestSupport.cs` | SaveAsync, _projections, Seed, AppendException, EventStore, ... |
| `src/Filin/tests/TypeManifestProviderTests.cs` | options, Configure, Configure, options |

## Connected Communities

- **Filin/tests +3 dirs · Set** (4 cross-edges)
- **Filin/tests +8 dirs** (1 cross-edges)
- **Filin/src +2 dirs** (1 cross-edges)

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
analyze(operation:"communities", id:"community-300")
explore(operation:"context", task:"understand Filin/tests +3 dirs · TestState", format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
