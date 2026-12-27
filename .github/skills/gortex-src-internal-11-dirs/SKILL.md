---
name: gortex-src-internal-11-dirs
description: "Work in the src/Internal +11 dirs area — 143 symbols across 19 files (84% cohesion)"
---

# src/Internal +11 dirs

143 symbols | 19 files | 84% cohesion

## When to Use

Use this skill when working on files in:
- `playground/Common/ValueObjects/ValueObjectJsonConverter.cs`
- `src/Filin.Abstractions/src/Storage/IStorageSerializer.cs`
- `src/Filin.EventStore.Postgres/src/EventStore.StreamAsyncEnumerator.cs`
- `src/Filin.EventStore.Postgres/src/EventStreamingService.cs`
- `src/Filin.EventStore.Postgres/src/Internal/EventStreamMessage.cs`
- `src/Filin.EventStore.Postgres/src/Internal/IDcbEventStream.cs`
- `src/Filin.EventStore.Postgres/src/Internal/PgCommandFactory.cs`
- `src/Filin.EventStore.Postgres/src/Internal/PgEventPayload.cs`
- `src/Filin.EventStore.Postgres/src/Internal/PgStoreJsonSerializerContext.cs`
- `src/Filin.EventStore.Postgres/tests/EventRowMapperTests.cs`
- `src/Filin.EventStore.Postgres/tests/Integration/EventStorePostgresTestHost.cs`
- `src/Filin.EventStore.Postgres/tests/Internal/TestEventDbDataReader.cs`
- `src/Filin.EventStore.Postgres/tests/Internal/TestStorageSerializer.cs`
- `src/Filin.EventStore.Postgres/tests/PgEventPayloadTests.cs`
- `src/Filin.ProjectionStore.AdoNet/src/ProjectionStore.cs`
- `src/Filin.ProjectionStore.AdoNet/tests/Integration/ProjectionStoreTestHost.cs`
- `src/Filin.ProjectionStore.AdoNet/tests/Internal/TestStorageSerializer.cs`
- `src/Filin/src/Serialization/JsonStorageSerializer.cs`
- `src/Filin/tests/FilinServiceCollectionExtensionsTests.cs`

## Key Files

| File | Symbols |
|------|---------|
| `playground/Common/ValueObjects/ValueObjectJsonConverter.cs` | value, writer, options, options, WritePrimitive, ... |
| `src/Filin.Abstractions/src/Storage/IStorageSerializer.cs` | input, Serialize, Deserialize, returnType, input |
| `src/Filin.EventStore.Postgres/src/EventStore.StreamAsyncEnumerator.cs` | eventSequenced, CanAdd |
| `src/Filin.EventStore.Postgres/src/EventStreamingService.cs` | _lastEventPosition, stoppingToken, NotActual, QueryStatus, Subscribe, ... |
| `src/Filin.EventStore.Postgres/src/Internal/EventStreamMessage.cs` | Event, eventSequenced |
| `src/Filin.EventStore.Postgres/src/Internal/IDcbEventStream.cs` | AddUnsafe, eventSequenced, eventSequenced, CanAdd |
| `src/Filin.EventStore.Postgres/src/Internal/PgCommandFactory.cs` | @event, serializer, command, AppendEvent |
| `src/Filin.EventStore.Postgres/src/Internal/PgEventPayload.cs` | ToEventSequenced |
| `src/Filin.EventStore.Postgres/src/Internal/PgStoreJsonSerializerContext.cs` | PgStoreJsonSerializerContext |
| `src/Filin.EventStore.Postgres/tests/EventRowMapperTests.cs` | Deserialize, input, input, returnType, Serialize |
| `src/Filin.EventStore.Postgres/tests/Integration/EventStorePostgresTestHost.cs` | Serialize, returnType, input, Deserialize, input, ... |
| `src/Filin.EventStore.Postgres/tests/Internal/TestEventDbDataReader.cs` | dataOffset, buffer, bufferOffset, GetBytes, ordinal, ... |
| `src/Filin.EventStore.Postgres/tests/Internal/TestStorageSerializer.cs` | input, Deserialize, SerializeCallCount, TestStorageSerializer, returnType, ... |
| `src/Filin.EventStore.Postgres/tests/PgEventPayloadTests.cs` | ToEventSequenced_MapsAllFields, ToEventSequenced_WhenNoTags_MapsDefaultTags, Deserialize_WhenJsonNull_ReturnsNull, ToEventSequenced_WhenTagArraysEmpty_MapsDefaultTags, Deserialize_WhenRequiredEventTypeMissing_Throws, ... |
| `src/Filin.ProjectionStore.AdoNet/src/ProjectionStore.cs` | GetUpsertBatchQuery, Ordinals, dataReader, IdHash, TimestampUtc, ... |
| `src/Filin.ProjectionStore.AdoNet/tests/Integration/ProjectionStoreTestHost.cs` | input, returnType, Serialize, JsonProjectionTestStorageSerializer, Deserialize, ... |
| `src/Filin.ProjectionStore.AdoNet/tests/Internal/TestStorageSerializer.cs` | SerializedInputs, Deserialize, Serialize, DeserializeCalls, _serializedInputs, ... |
| `src/Filin/src/Serialization/JsonStorageSerializer.cs` | Options, JsonStorageSerializer, input, Deserialize, type, ... |
| `src/Filin/tests/FilinServiceCollectionExtensionsTests.cs` | Serialize, type, Deserialize, CustomStorageSerializer, input, ... |

## Entry Points

- `src/Filin.EventStore.Postgres/src/EventStreamingService.cs::EventStreamingService.ExecuteAsync`

## Connected Communities

- **Release.Automation/src +1 dirs** (7 cross-edges)
- **Filin.ProjectionStore.AdoNet/src** (6 cross-edges)
- **tests/Internal · Add** (2 cross-edges)
- **tests/Filin.Generators.Tests +14 dirs** (2 cross-edges)
- **Filin.EventStore.Postgres/src +11 dirs** (2 cross-edges)
- **Filin.EventStore.Postgres · EventStreamMessage** (1 cross-edges)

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
analyze(operation:"communities", id:"community-281")
explore(operation:"context", task:"understand src/Internal +11 dirs", format:"gcx")
relations(operation:"usages", target:{symbol:"src/Filin.EventStore.Postgres/src/EventStreamingService.cs::EventStreamingService.ExecuteAsync"}, format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
