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
| `src/Filin.Abstractions/src/Exceptions/EventStoreException.cs` | EventStoreException.<init>, message, EventStoreException, innerException, EventStoreException.<init>, ... |
| `src/Filin.Abstractions/src/Storage/AppendCondition.cs` | FailIfEventsMatch, After, AppendCondition |
| `src/Filin.Abstractions/src/Storage/AppendResult.cs` | GetEnumerator, hasConflict, Empty, @event, AppendResult, ... |
| `src/Filin.Abstractions/src/Storage/IEventStore.cs` | AppendAsync, dcbEvents, cancellationToken, appendCondition |
| `src/Filin.EventStore.Postgres/src/EventStore.cs` | cancellationToken, dcbEvents, AppendAsync, AppendAsync, events, ... |
| `src/Filin.EventStore.Postgres/src/Internal/AppendEventsBlockWrapper.cs` | resp, Dispose, TrySetResult, CancellationToken, _disp, ... |
| `src/Filin.EventStore.Postgres/tests/AppendEventsBlockWrapperTests.cs` | AppendEventsBlockWrapperTests, Constructor_WhenAppendEventsBlockIsNull_ThrowsArgumentNullException, _appendEventsBlockMock, Dispose_DisposesUnderlyingLink, AppendEventsBlockWrapperTests.<init>, ... |
| `src/Filin/tests/StateManagerTests.cs` | AppendAsync, dcbEvents, appendCondition, appendCondition, AppendAsync, ... |
| `src/Filin/tests/StubEventStore.cs` | appendCondition, dcbEvent, appendCondition, AppendAsync, dcbEvent, ... |
| `src/Filin/tests/TestSupport.cs` | _conditions, appendCondition, dcbEvent, cancellationToken, appendCondition, ... |

## Connected Communities

- **Filin.EventStore.Postgres/src +11 dirs** (3 cross-edges)
- **Storage/DataFlow +4 dirs** (2 cross-edges)
- **Filin/tests +5 dirs** (2 cross-edges)

## How to Explore

```
analyze(operation:"communities", id:"community-250")
explore(operation:"context", task:"understand src/Storage +5 dirs", format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
