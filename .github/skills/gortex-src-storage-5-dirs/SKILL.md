---
name: gortex-src-storage-5-dirs
description: "Work in the src/Storage +5 dirs area — 109 symbols across 10 files (78% cohesion)"
---

# src/Storage +5 dirs

109 symbols | 10 files | 78% cohesion

## When to Use

Use this skill when working on files in:
- `src/Filin.Abstractions/src/Exceptions/EventStoreException.cs`
- `src/Filin.Abstractions/src/Storage/AppendCondition.cs`
- `src/Filin.Abstractions/src/Storage/AppendResult.cs`
- `src/Filin.Abstractions/src/Storage/IEventStore.cs`
- `src/Filin.EventStore.Postgres/src/EventStore.cs`
- `src/Filin.EventStore.Postgres/src/Internal/AppendEventsBlockWrapper.cs`
- `src/Filin.EventStore.Postgres/tests/AppendEventsBlockWrapperTests.cs`
- `src/Filin/tests/StateManagerTests.cs`
- `src/Filin/tests/StubEventStore.cs`
- `src/Filin/tests/TestSupport.cs`

## Key Files

| File | Symbols |
|------|---------|
| `src/Filin.Abstractions/src/Exceptions/EventStoreException.cs` | message, EventStoreException, message, innerException, EventStoreException.<init>, ... |
| `src/Filin.Abstractions/src/Storage/AppendCondition.cs` | AppendCondition, After, FailIfEventsMatch |
| `src/Filin.Abstractions/src/Storage/AppendResult.cs` | GetEnumerator, AppendResult.<init>, AppendResult.<init>, Count, _ts, ... |
| `src/Filin.Abstractions/src/Storage/IEventStore.cs` | cancellationToken, appendCondition, AppendAsync, dcbEvents |
| `src/Filin.EventStore.Postgres/src/EventStore.cs` | dcbEvents, events, dcbEvent, AppendAsync, appendCondition, ... |
| `src/Filin.EventStore.Postgres/src/Internal/AppendEventsBlockWrapper.cs` | _disposed, appendEventsBlock, @event, AppendEventsBlockWrapper.<init>, AppendEventsBlockWrapper, ... |
| `src/Filin.EventStore.Postgres/tests/AppendEventsBlockWrapperTests.cs` | Dispose_CalledMultipleTimes_DisposesOnlyOnce, AppendEventsAsync_WhenPostFails_ThrowsEventStoreException, Constructor_WhenValid_CallsLinkTo, AppendEventsBlockWrapperTests, _appendEventsBlockMock, ... |
| `src/Filin/tests/StateManagerTests.cs` | dcbEvent, dcbEvents, AppendAsync, cancellationToken, appendCondition, ... |
| `src/Filin/tests/StubEventStore.cs` | cancellationToken, appendCondition, dcbEvent, cancellationToken, appendCondition, ... |
| `src/Filin/tests/TestSupport.cs` | cancellationToken, appendCondition, appendCondition, _conditions, dcbEvent, ... |

## Connected Communities

- **Filin.EventStore.Postgres/src +11 dirs** (3 cross-edges)
- **Storage/DataFlow +4 dirs** (2 cross-edges)
- **Filin/tests +3 dirs · TestState** (2 cross-edges)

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
analyze(operation:"communities", id:"community-252")
explore(operation:"context", task:"understand src/Storage +5 dirs", format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
