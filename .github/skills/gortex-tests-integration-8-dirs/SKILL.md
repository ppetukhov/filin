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

## How to Explore

```
analyze(operation:"communities", id:"community-280")
explore(operation:"context", task:"understand tests/Integration +8 dirs", format:"gcx")
relations(operation:"usages", target:{symbol:"src/Filin.ProjectionStore.AdoNet/tests/Integration/ProjectionStorePostgresIntegrationTests.cs::ProjectionStorePostgresIntegrationTests.SaveAndClear_RespectsPositionOrderingAndPayloadGuard"}, format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
