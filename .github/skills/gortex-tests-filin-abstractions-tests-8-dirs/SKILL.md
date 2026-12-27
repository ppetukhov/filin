---
name: gortex-tests-filin-abstractions-tests-8-dirs
description: "Work in the tests/Filin.Abstractions.Tests +8 dirs area — 137 symbols across 11 files (81% cohesion)"
---

# tests/Filin.Abstractions.Tests +8 dirs

137 symbols | 11 files | 81% cohesion

## When to Use

Use this skill when working on files in:
- `eng/Release.Automation/src/AnalyzerReleasesManager.cs`
- `src/Common/Text/ValueStringBuilder.cs`
- `src/Filin.Abstractions/gen/Filin.CodeFixes/DuplicateEventTypeCodeFixProvider.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.Emitter.cs`
- `src/Filin.Abstractions/src/EventType.cs`
- `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/EventPositionTests.cs`
- `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/EventTypeTests.cs`
- `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/ProjectionIdTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/GeneratorTestHelper.cs`
- `src/Filin.EventStore.Postgres/src/Internal/PgCommandFactory.cs`
- `src/Filin.EventStore.Postgres/tests/ValueStringBuilderTests.cs`

## Key Files

| File | Symbols |
|------|---------|
| `eng/Release.Automation/src/AnalyzerReleasesManager.cs` | GetRelatedProjectDirectories, project |
| `src/Common/Text/ValueStringBuilder.cs` | ValueStringBuilder, _pos, value, AsSpan, initialBuffer, ... |
| `src/Filin.Abstractions/gen/Filin.CodeFixes/DuplicateEventTypeCodeFixProvider.cs` | constructor, attribute, UpdateAttribute, version |
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.Emitter.cs` | membersFactory, token, T, queries, queries, ... |
| `src/Filin.Abstractions/src/EventType.cs` | provider, charsWritten, destination, AsSpan, format, ... |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/EventPositionTests.cs` | EventPosition_IUtf8SpanFormattable_TryFormat |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/EventTypeTests.cs` | name, EventType_Constructor_From_String, expectedHash, expectedIsDefault, EventType_IUtf8SpanFormattable_TryFormat |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/ProjectionIdTests.cs` | ProjectionId_IUtf8SpanFormattable_TryFormat |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/GeneratorTestHelper.cs` | FormatSources, result |
| `src/Filin.EventStore.Postgres/src/Internal/PgCommandFactory.cs` | GetPlaceHolder, query, appendCondition, CreateAppendCommandText, CreateAppendEventCommand, ... |
| `src/Filin.EventStore.Postgres/tests/ValueStringBuilderTests.cs` | Append_Span_AddsContentCorrectly, Length_Set_ExceedingCapacity_ThrowsInDebug, UseAfterDispose_SafeDefaultBehavior, ValueStringBuilderTests, Append_String_Null_DoesNothing, ... |

## Connected Communities

- **src/Internal +11 dirs** (8 cross-edges)
- **tests/Filin.Generators.Tests +14 dirs** (4 cross-edges)
- **gen/Filin.Generators · Add** (1 cross-edges)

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
analyze(operation:"communities", id:"community-252")
explore(operation:"context", task:"understand tests/Filin.Abstractions.Tests +8 dirs", format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
