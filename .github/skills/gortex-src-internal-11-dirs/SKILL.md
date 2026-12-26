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

## How to Explore

```
analyze(operation:"communities", id:"community-281")
explore(operation:"context", task:"understand src/Internal +11 dirs", format:"gcx")
relations(operation:"usages", target:{symbol:"src/Filin.EventStore.Postgres/src/EventStreamingService.cs::EventStreamingService.ExecuteAsync"}, format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
