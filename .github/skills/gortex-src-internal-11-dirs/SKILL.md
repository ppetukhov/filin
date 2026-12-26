---
name: gortex-src-internal-11-dirs
description: "Work in the src/Internal +11 dirs area — 124 symbols across 21 files (81% cohesion)"
---

# src/Internal +11 dirs

124 symbols | 21 files | 81% cohesion

## When to Use

Use this skill when working on files in:
- `playground/Common/ValueObjects/ValueObjectJsonConverter.cs`
- `src/Filin.Abstractions/src/Storage/IStorageSerializer.cs`
- `src/Filin.EventStore.Postgres/src/EventStore.StreamAsyncEnumerable.cs`
- `src/Filin.EventStore.Postgres/src/EventStore.StreamAsyncEnumerator.cs`
- `src/Filin.EventStore.Postgres/src/EventStreamingService.cs`
- `src/Filin.EventStore.Postgres/src/Internal/EventStreamMessage.cs`
- `src/Filin.EventStore.Postgres/src/Internal/IDcbEventStream.cs`
- `src/Filin.EventStore.Postgres/src/Internal/PgCommandFactory.cs`
- `src/Filin.EventStore.Postgres/src/Internal/PgEventPayload.cs`
- `src/Filin.EventStore.Postgres/src/Internal/PgStoreJsonSerializerContext.cs`
- `src/Filin.EventStore.Postgres/src/Internal/StreamCommand.cs`
- `src/Filin.EventStore.Postgres/tests/EventRowMapperTests.cs`
- `src/Filin.EventStore.Postgres/tests/FilinServiceCollectionExtensionsTests.cs`
- `src/Filin.EventStore.Postgres/tests/Integration/EventStorePostgresTestHost.cs`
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
| `playground/Common/ValueObjects/ValueObjectJsonConverter.cs` | Write, options, writer, writer, options, ... |
| `src/Filin.Abstractions/src/Storage/IStorageSerializer.cs` | Deserialize, Serialize, returnType, input, input |
| `src/Filin.EventStore.Postgres/src/EventStore.StreamAsyncEnumerable.cs` | OnDispose, subscriber |
| `src/Filin.EventStore.Postgres/src/EventStore.StreamAsyncEnumerator.cs` | CanAdd, eventSequenced |
| `src/Filin.EventStore.Postgres/src/EventStreamingService.cs` | _weakConsumers, _logger, NotActual, None, Subscribe, ... |
| `src/Filin.EventStore.Postgres/src/Internal/EventStreamMessage.cs` | Unsubscribe, Command, other, enumerator, EventStreamMessage, ... |
| `src/Filin.EventStore.Postgres/src/Internal/IDcbEventStream.cs` | eventSequenced, Query, AddUnsafe, IsActive, CanAdd, ... |
| `src/Filin.EventStore.Postgres/src/Internal/PgCommandFactory.cs` | @event, command, serializer, AppendEvent |
| `src/Filin.EventStore.Postgres/src/Internal/PgEventPayload.cs` | ToEventSequenced |
| `src/Filin.EventStore.Postgres/src/Internal/PgStoreJsonSerializerContext.cs` | PgStoreJsonSerializerContext |
| `src/Filin.EventStore.Postgres/src/Internal/StreamCommand.cs` | Subscriber, StreamCommand, Subscriber, UnsubscribeCommand, SubscribeCommand, ... |
| `src/Filin.EventStore.Postgres/tests/EventRowMapperTests.cs` | input, Serialize, input, Deserialize, returnType |
| `src/Filin.EventStore.Postgres/tests/FilinServiceCollectionExtensionsTests.cs` | AddEventStorePostgres_RegistersServicesAndBindsConfiguration |
| `src/Filin.EventStore.Postgres/tests/Integration/EventStorePostgresTestHost.cs` | JsonTestStorageSerializer, Serialize, Deserialize, returnType, input, ... |
| `src/Filin.EventStore.Postgres/tests/Internal/TestStorageSerializer.cs` | returnType, input, SerializeCallCount, Deserialize, Serialize, ... |
| `src/Filin.EventStore.Postgres/tests/PgEventPayloadTests.cs` | ToEventSequenced_WhenNoTags_MapsDefaultTags, Deserialize_WhenRequiredEventTypeMissing_Throws, ToEventSequenced_WhenTagArraysEmpty_MapsDefaultTags, PgEventPayloadTests, ToEventSequenced_MapsAllFields, ... |
| `src/Filin.ProjectionStore.AdoNet/src/ProjectionStore.cs` | projection, SaveAsync, cancellationToken |
| `src/Filin.ProjectionStore.AdoNet/tests/Integration/ProjectionStoreTestHost.cs` | returnType, JsonProjectionTestStorageSerializer, Deserialize, input, Serialize, ... |
| `src/Filin.ProjectionStore.AdoNet/tests/Internal/TestStorageSerializer.cs` | Serialize, returnType, _deserializeCalls, DeserializeCalls, SerializedBytes, ... |
| `src/Filin/src/Serialization/JsonStorageSerializer.cs` | Deserialize, input, Serialize, Options, JsonStorageSerializer, ... |
| `src/Filin/tests/FilinServiceCollectionExtensionsTests.cs` | Deserialize, Serialize, type, input, CustomStorageSerializer, ... |

## Entry Points

- `src/Filin.EventStore.Postgres/src/EventStreamingService.cs::EventStreamingService.ExecuteAsync`
- `src/Filin.EventStore.Postgres/tests/FilinServiceCollectionExtensionsTests.cs::FilinServiceCollectionExtensionsTests.AddEventStorePostgres_RegistersServicesAndBindsConfiguration`

## Connected Communities

- **Release.Automation/src +1 dirs** (7 cross-edges)
- **Filin.ProjectionStore.AdoNet/src** (3 cross-edges)
- **tests/Internal · Add** (2 cross-edges)
- **tests/Filin.Generators.Tests +14 dirs** (1 cross-edges)
- **Filin.EventStore.Postgres · CreateEnumerable** (1 cross-edges)
- **Filin.EventStore.Postgres/src +11 dirs** (1 cross-edges)

## How to Explore

```
analyze(operation:"communities", id:"community-279")
explore(operation:"context", task:"understand src/Internal +11 dirs", format:"gcx")
relations(operation:"usages", target:{symbol:"src/Filin.EventStore.Postgres/src/EventStreamingService.cs::EventStreamingService.ExecuteAsync"}, format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
