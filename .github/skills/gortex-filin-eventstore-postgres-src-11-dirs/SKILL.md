---
name: gortex-filin-eventstore-postgres-src-11-dirs
description: "Work in the Filin.EventStore.Postgres/src +11 dirs area — 202 symbols across 23 files (77% cohesion)"
---

# Filin.EventStore.Postgres/src +11 dirs

202 symbols | 23 files | 77% cohesion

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
| `src/Filin.Abstractions/src/DcbEventSequenced.cs` | Timestamp, Event, Position, DcbEventSequenced |
| `src/Filin.Abstractions/src/Storage/AppendResult.cs` | events, AppendResult.<init> |
| `src/Filin.Abstractions/src/Storage/IEventStore.cs` | AppendAsync, query, dcbEvent, query, IEventStore, ... |
| `src/Filin.EventStore.Postgres/src/DataFlow/AppendEventsBlock.cs` | AppendEventsInner, command, cancellationToken, state, AppendEventInner, ... |
| `src/Filin.EventStore.Postgres/src/EventStore.AsyncEnumerable.cs` | Position, GetAsyncEnumerator, _ordinals, EventStore, disposeAsync, ... |
| `src/Filin.EventStore.Postgres/src/EventStore.StreamAsyncEnumerable.cs` | subscriber, OnSubscribe, StreamAsyncEnumerable, CreateChannel, messageWriter, ... |
| `src/Filin.EventStore.Postgres/src/EventStore.StreamAsyncEnumerator.cs` | Query, DisposeAsync, IsActive, _disposed, _readCount, ... |
| `src/Filin.EventStore.Postgres/src/EventStore.cs` | query, query, afterPosition, EventStoreException, Subscribe, ... |
| `src/Filin.EventStore.Postgres/src/Logger.cs` | ConflictAppendingEvents, exception, logger, logger, logger, ... |
| `src/Filin.EventStore.Postgres/tests/EventRowMapperTests.cs` | Dispose, ReadEvent_WhenEventTypeNotMapped_ThrowsEventStoreException, DisposeQuietlyAsync_WhenDisposeThrows_SwallowsException, CapturingSerializer, Input, ... |
| `src/Filin.EventStore.Postgres/tests/EventStoreTests.cs` | ReadAsync_WhenTokenCanceledBeforeEnumeration_Throws, Subscribe_WhenTokenCanceledBeforeEnumeration_Throws |
| `src/Filin.EventStore.Postgres/tests/Integration/EventStorePostgresFixture.cs` | cancellationToken, WaitForListenerAsync, ResetAsync, cancellationToken |
| `src/Filin.EventStore.Postgres/tests/Integration/EventStorePostgresIntegrationTests.cs` | Read_WithDebugLogger_LogsReadLifecycleAndCancellation, CancellationToken, eventType, tags, ReadAllAsync, ... |
| `src/Filin.EventStore.Postgres/tests/Integration/EventStorePostgresTestHost.cs` | _hostedServices, OtherEventType, configure, StartAsync, hostedServices, ... |
| `src/Filin.EventStore.Postgres/tests/Internal/TestAsyncEnumerator.cs` | TestAsyncEnumerator, _items, MoveNextAsync, DisposeAsync, IsDisposed, ... |
| `src/Filin.ProjectionStore.AdoNet/src/ProjectionStore.cs` | cancellationToken, InitQueriesAsync |
| `src/Filin.ProjectionStore.AdoNet/src/StorageQueries.cs` | StorageQueries, ReadStorageKey, UpsertBatchStorageKey, UpsertStorageKey, ClearStorageKey |
| `src/Filin.ProjectionStore.AdoNet/tests/Internal/TestDbCommand.cs` | ExecuteNonQuery, ExecuteNonQueryAsync, cancellationToken |
| `src/Filin/src/Internal/StateManager.cs` | request, LoadStateAsync |
| `src/Filin/tests/Integration/FilinPostgresIntegrationTests.cs` | host, ReadAllEventsAsync |
| `src/Filin/tests/StateManagerTests.cs` | query, after, ReadCore, ReadAsync, query, ... |
| `src/Filin/tests/StubEventStore.cs` | _events, Subscribe, query, after, query, ... |
| `src/Filin/tests/TestSupport.cs` | query, after, Subscribe, ReadAsync, after, ... |

## Entry Points

- `src/Filin.EventStore.Postgres/tests/Integration/EventStorePostgresIntegrationTests.cs::EventStorePostgresIntegrationTests.Read_SupportsFiltersWildcardsAfterPositionAndBatchPagination`
- `src/Filin.EventStore.Postgres/tests/Integration/EventStorePostgresIntegrationTests.cs::EventStorePostgresIntegrationTests.Append_ConflictConditions_AndAfterPosition_AreEvaluatedByDatabase`
- `src/Filin.EventStore.Postgres/tests/Integration/EventStorePostgresIntegrationTests.cs::EventStorePostgresIntegrationTests.Subscribe_ReceivesHistoricalAndLiveMatchingEvents_AndSkipsNonMatching`
- `src/Filin.EventStore.Postgres/tests/Integration/EventStorePostgresIntegrationTests.cs::EventStorePostgresIntegrationTests.Append_EmptyCollection_BatchAndSingle_PreserveOrderAndPositions`
- `src/Filin.EventStore.Postgres/tests/Integration/EventStorePostgresIntegrationTests.cs::EventStorePostgresIntegrationTests.AppendAndRead_SingleEvent_RoundTripsPayloadTagsAndTimestamp`

## Connected Communities

- **tests/Filin.Generators.Tests +14 dirs** (7 cross-edges)
- **Filin.EventStore.Postgres · CreateEnumerable** (2 cross-edges)
- **Release.Automation/src +1 dirs** (2 cross-edges)
- **Filin/tests +3 dirs · Set** (1 cross-edges)
- **Filin/tests +9 dirs** (1 cross-edges)
- **Filin.ProjectionStore.AdoNet/src** (1 cross-edges)
- **Filin.EventStore.Postgres · ColumnNames** (1 cross-edges)
- **tests/Internal · Add** (1 cross-edges)

## How to Explore

```
analyze(operation:"communities", id:"community-262")
explore(operation:"context", task:"understand Filin.EventStore.Postgres/src +11 dirs", format:"gcx")
relations(operation:"usages", target:{symbol:"src/Filin.EventStore.Postgres/tests/Integration/EventStorePostgresIntegrationTests.cs::EventStorePostgresIntegrationTests.Read_SupportsFiltersWildcardsAfterPositionAndBatchPagination"}, format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
