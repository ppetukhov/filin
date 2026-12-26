---
name: gortex-filin-eventstore-postgres-src-11-dirs
description: "Work in the Filin.EventStore.Postgres/src +11 dirs area — 169 symbols across 23 files (76% cohesion)"
---

# Filin.EventStore.Postgres/src +11 dirs

169 symbols | 23 files | 76% cohesion

## When to Use

Use this skill when working on files in:
- `src/Filin.Abstractions/src/DcbEventSequenced.cs`
- `src/Filin.Abstractions/src/Storage/AppendResult.cs`
- `src/Filin.Abstractions/src/Storage/IEventStore.cs`
- `src/Filin.EventStore.Postgres/src/DataFlow/AppendEventsBlock.cs`
- `src/Filin.EventStore.Postgres/src/EventStore.AsyncEnumerable.cs`
- `src/Filin.EventStore.Postgres/src/EventStore.StreamAsyncEnumerable.cs`
- `src/Filin.EventStore.Postgres/src/EventStore.StreamAsyncEnumerator.cs`
- `src/Filin.EventStore.Postgres/src/EventStore.cs`
- `src/Filin.EventStore.Postgres/src/Logger.cs`
- `src/Filin.EventStore.Postgres/tests/EventRowMapperTests.cs`
- `src/Filin.EventStore.Postgres/tests/EventStoreTests.cs`
- `src/Filin.EventStore.Postgres/tests/Integration/EventStorePostgresFixture.cs`
- `src/Filin.EventStore.Postgres/tests/Integration/EventStorePostgresIntegrationTests.cs`
- `src/Filin.EventStore.Postgres/tests/Integration/EventStorePostgresTestHost.cs`
- `src/Filin.EventStore.Postgres/tests/Internal/TestAsyncEnumerator.cs`
- `src/Filin.ProjectionStore.AdoNet/src/ProjectionStore.cs`
- `src/Filin.ProjectionStore.AdoNet/src/StorageQueries.cs`
- `src/Filin.ProjectionStore.AdoNet/tests/Internal/TestDbCommand.cs`
- `src/Filin/src/Internal/StateManager.cs`
- `src/Filin/tests/Integration/FilinPostgresIntegrationTests.cs`
- `src/Filin/tests/StateManagerTests.cs`
- `src/Filin/tests/StubEventStore.cs`
- `src/Filin/tests/TestSupport.cs`

## Key Files

| File | Symbols |
|------|---------|
| `src/Filin.Abstractions/src/DcbEventSequenced.cs` | Event, DcbEventSequenced, Timestamp, Position |
| `src/Filin.Abstractions/src/Storage/AppendResult.cs` | AppendResult.<init>, events |
| `src/Filin.Abstractions/src/Storage/IEventStore.cs` | cancellationToken, query, appendCondition, after, ReadAsync, ... |
| `src/Filin.EventStore.Postgres/src/DataFlow/AppendEventsBlock.cs` | cancellationToken, state, command, cancellationToken, AppendEventInner, ... |
| `src/Filin.EventStore.Postgres/src/EventStore.AsyncEnumerable.cs` | Current, DisposeQuietlyAsync, _reader, _readCount, AsyncEnumerable, ... |
| `src/Filin.EventStore.Postgres/src/EventStore.StreamAsyncEnumerable.cs` | cancellationToken, subscriber, StreamAsyncEnumerable, OnSubscribe, cancellationToken, ... |
| `src/Filin.EventStore.Postgres/src/EventStore.StreamAsyncEnumerator.cs` | MoveNextAsync, StreamAsyncEnumerator, _disposed, Current, _readCount, ... |
| `src/Filin.EventStore.Postgres/src/EventStore.cs` | query, afterPosition, _logger, EventStoreException, afterPosition, ... |
| `src/Filin.EventStore.Postgres/src/Logger.cs` | EventsAppended, logger, ConflictAppendingEvents, EventsCount, logger, ... |
| `src/Filin.EventStore.Postgres/tests/EventRowMapperTests.cs` | DisposeQuietlyAsync_WhenDisposeSucceeds_InvokesCallback, DisposeQuietlyAsync_WhenDisposeThrows_SwallowsException |
| `src/Filin.EventStore.Postgres/tests/EventStoreTests.cs` | ReadAsync_WhenTokenCanceledBeforeEnumeration_Throws, Subscribe_WhenTokenCanceledBeforeEnumeration_Throws |
| `src/Filin.EventStore.Postgres/tests/Integration/EventStorePostgresFixture.cs` | cancellationToken, cancellationToken, ResetAsync, WaitForListenerAsync |
| `src/Filin.EventStore.Postgres/tests/Integration/EventStorePostgresIntegrationTests.cs` | prefix, Read_WithDebugLogger_LogsReadLifecycleAndCancellation, Read_WhenEventTypeIsNotMapped_ThrowsEventStoreException, EventStorePostgresIntegrationTests, cancellationToken, ... |
| `src/Filin.EventStore.Postgres/tests/Integration/EventStorePostgresTestHost.cs` | Name, IntegrationTestEvents, EventStoreTestPayload, StartAsync, EventStorePostgresTestHost, ... |
| `src/Filin.EventStore.Postgres/tests/Internal/TestAsyncEnumerator.cs` | Current, IsDisposed, TestAsyncEnumerator, _items, DisposeAsync, ... |
| `src/Filin.ProjectionStore.AdoNet/src/ProjectionStore.cs` | cancellationToken, InitQueriesAsync |
| `src/Filin.ProjectionStore.AdoNet/src/StorageQueries.cs` | UpsertStorageKey, StorageQueries, ReadStorageKey, UpsertBatchStorageKey, ClearStorageKey |
| `src/Filin.ProjectionStore.AdoNet/tests/Internal/TestDbCommand.cs` | cancellationToken, ExecuteNonQuery, ExecuteNonQueryAsync |
| `src/Filin/src/Internal/StateManager.cs` | LoadStateAsync, request, _inMemoryOnly |
| `src/Filin/tests/Integration/FilinPostgresIntegrationTests.cs` | ReadAllEventsAsync, host |
| `src/Filin/tests/StateManagerTests.cs` | query, Subscribe, after, after, query, ... |
| `src/Filin/tests/StubEventStore.cs` | query, after, ReadAsync, query, _events, ... |
| `src/Filin/tests/TestSupport.cs` | ReadCore, query, after, Subscribe, ReadAsync, ... |

## Entry Points

- `src/Filin.EventStore.Postgres/tests/Integration/EventStorePostgresIntegrationTests.cs::EventStorePostgresIntegrationTests.Read_SupportsFiltersWildcardsAfterPositionAndBatchPagination`
- `src/Filin.EventStore.Postgres/tests/Integration/EventStorePostgresIntegrationTests.cs::EventStorePostgresIntegrationTests.Append_ConflictConditions_AndAfterPosition_AreEvaluatedByDatabase`
- `src/Filin.EventStore.Postgres/tests/Integration/EventStorePostgresIntegrationTests.cs::EventStorePostgresIntegrationTests.Subscribe_ReceivesHistoricalAndLiveMatchingEvents_AndSkipsNonMatching`
- `src/Filin.EventStore.Postgres/tests/Integration/EventStorePostgresIntegrationTests.cs::EventStorePostgresIntegrationTests.Append_EmptyCollection_BatchAndSingle_PreserveOrderAndPositions`
- `src/Filin.EventStore.Postgres/tests/Integration/EventStorePostgresIntegrationTests.cs::EventStorePostgresIntegrationTests.AppendAndRead_SingleEvent_RoundTripsPayloadTagsAndTimestamp`

## Connected Communities

- **tests/Filin.Generators.Tests +14 dirs** (6 cross-edges)
- **Filin.EventStore.Postgres · ReadEvent** (3 cross-edges)
- **Filin.EventStore.Postgres · EventStreamMessage** (2 cross-edges)
- **Release.Automation/src +1 dirs** (2 cross-edges)
- **Filin/tests +3 dirs · Set** (1 cross-edges)
- **Filin.ProjectionStore.AdoNet/src** (1 cross-edges)
- **tests/Internal · Add** (1 cross-edges)
- **Filin/tests +8 dirs** (1 cross-edges)
- **Filin.EventStore.Postgres · ColumnNames** (1 cross-edges)
- **src/Internal +11 dirs** (1 cross-edges)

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
analyze(operation:"communities", id:"community-264")
explore(operation:"context", task:"understand Filin.EventStore.Postgres/src +11 dirs", format:"gcx")
relations(operation:"usages", target:{symbol:"src/Filin.EventStore.Postgres/tests/Integration/EventStorePostgresIntegrationTests.cs::EventStorePostgresIntegrationTests.Read_SupportsFiltersWildcardsAfterPositionAndBatchPagination"}, format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
