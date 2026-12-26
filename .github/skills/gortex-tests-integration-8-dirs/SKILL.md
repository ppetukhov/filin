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
| `src/Filin.Abstractions/src/EventPosition.cs` | Value, utf8Destination, bytesWritten, TryFormat, provider, ... |
| `src/Filin.Abstractions/src/Storage/IProjectionStore.cs` | cancellationToken, cancellationToken, projectionId, SaveAsync, projectionId, ... |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/EventPositionTests.cs` | EventPosition_ToString_Return_Number_With_Format_D, EventPosition_ToString_Return_Zero_When_IsDefault |
| `src/Filin.ProjectionStore.AdoNet/src/ProjectionStore.cs` | LoadAsync, GetPayloadType, projectionId, cancellationToken, projectionId |
| `src/Filin.ProjectionStore.AdoNet/src/ProjectionStoreLogger.cs` | StateReadError, Exception, Exception, ProjectionId, ProjectionId, ... |
| `src/Filin.ProjectionStore.AdoNet/tests/Integration/ProjectionStorePostgresFixture.cs` | ResetAsync, cancellationToken |
| `src/Filin.ProjectionStore.AdoNet/tests/Integration/ProjectionStorePostgresIntegrationTests.cs` | Timestamp, CountRowsAsync, id, projectorId, SaveAndLoad_DefaultKey_RoundTrips, ... |
| `src/Filin.ProjectionStore.AdoNet/tests/Integration/ProjectionStoreTestHost.cs` | StartAsync, loggerFactory, ProjectionStoreTestHost.<init>, OtherProjector, _services, ... |
| `src/Filin.ProjectionStore.AdoNet/tests/Internal/ProjectionStoreTestContext.cs` | timestampUtc, payload, CreateId, position, key, ... |
| `src/Filin.ProjectionStore.AdoNet/tests/Internal/TestDbParameterCollection.cs` | Clear |
| `src/Filin.ProjectionStore.AdoNet/tests/ProjectionStoreTests.cs` | LoadAsync_WhenInitializationFails_DoesNotCacheFailure, SaveAsync_BatchNullProjections_ShouldThrowArgumentNullException, ProjectionStoreTests, Token, LoadAsync_WhenProjectorTypeIsNotRegistered_ThrowsProjectionStoreException, ... |
| `src/Filin/src/Internal/StateManager.cs` | projectionId, CacheItemFactory |
| `src/Filin/tests/TestSupport.cs` | projectionId, cancellationToken, LoadAsync, cancellationToken, projectionId, ... |

## Entry Points

- `src/Filin.ProjectionStore.AdoNet/tests/Integration/ProjectionStorePostgresIntegrationTests.cs::ProjectionStorePostgresIntegrationTests.SaveAndClear_RespectsPositionOrderingAndPayloadGuard`
- `src/Filin.ProjectionStore.AdoNet/tests/ProjectionStoreTests.cs::ProjectionStoreTests.LoadAsync_WhenProjectionExists_ReturnsProjectionAndCachesQueries`
- `src/Filin.ProjectionStore.AdoNet/tests/Integration/ProjectionStorePostgresIntegrationTests.cs::ProjectionStorePostgresIntegrationTests.SaveAndLoad_IsolatesProjectionByProjectorAndKey`

## Connected Communities

- **Filin.ProjectionStore.AdoNet/src** (10 cross-edges)
- **Filin.EventStore.Postgres/src +11 dirs** (6 cross-edges)
- **Filin.ProjectionStore.AdoNet/tests** (3 cross-edges)
- **tests/Internal +1 dirs** (1 cross-edges)
- **Filin/tests +5 dirs** (1 cross-edges)

## How to Explore

```
analyze(operation:"communities", id:"community-278")
explore(operation:"context", task:"understand tests/Integration +8 dirs", format:"gcx")
relations(operation:"usages", target:{symbol:"src/Filin.ProjectionStore.AdoNet/tests/Integration/ProjectionStorePostgresIntegrationTests.cs::ProjectionStorePostgresIntegrationTests.SaveAndClear_RespectsPositionOrderingAndPayloadGuard"}, format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
