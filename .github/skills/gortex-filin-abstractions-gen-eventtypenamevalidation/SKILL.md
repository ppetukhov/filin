---
name: gortex-filin-abstractions-gen-eventtypenamevalidation
description: "Work in the Filin.Abstractions/gen · EventTypeNameValidation area — 96 symbols across 9 files (69% cohesion)"
---

# Filin.Abstractions/gen · EventTypeNameValidation

96 symbols | 9 files | 69% cohesion

## When to Use

Use this skill when working on files in:
- `src/Filin.Abstractions/gen/Filin.CodeFixes/InvalidEventTypeNameCodeFixProvider.cs`
- `src/Filin.Abstractions/gen/Filin.CodeFixes/InvalidProjectorNameCodeFixProvider.cs`
- `src/Filin.Abstractions/gen/Filin.CodeFixes/Localization.cs`
- `src/Filin.Abstractions/gen/Filin.CodeFixes/QueryEventTypesFixAllProvider.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/EventTypeAttributeSyntax.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/EventTypeCatalog.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/EventTypeNameValidation.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/ProjectorNameValidation.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/UnusedEventTypeAnalyzer.cs`

## Key Files

| File | Symbols |
|------|---------|
| `src/Filin.Abstractions/gen/Filin.CodeFixes/InvalidEventTypeNameCodeFixProvider.cs` | context, RemoveAttributeAsync, semanticModel, diagnostic, context, ... |
| `src/Filin.Abstractions/gen/Filin.CodeFixes/InvalidProjectorNameCodeFixProvider.cs` | RemoveAttributeAsync, document, targetExpression, replacement, RegisterCodeFixesAsync, ... |
| `src/Filin.Abstractions/gen/Filin.CodeFixes/Localization.cs` | GetReplaceQueryEventTypeTitle, eventTypeName |
| `src/Filin.Abstractions/gen/Filin.CodeFixes/QueryEventTypesFixAllProvider.cs` | context, GetDocuments, TryGetConstructor, GetFixAsync, fixAllContext, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/EventTypeAttributeSyntax.cs` | HasVersionParameter, constructor |
| `src/Filin.Abstractions/gen/Filin.Generators/EventTypeCatalog.cs` | eventTypeAttribute, type, declarations, VisitType, canonicalNames |
| `src/Filin.Abstractions/gen/Filin.Generators/EventTypeNameValidation.cs` | name, baseName, HasVersionSuffix, versionSpecified, character, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/ProjectorNameValidation.cs` | ProjectorNameValidation, versionSpecified, IsValidProjectorName, SanitizeProjectorName, name, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/UnusedEventTypeAnalyzer.cs` | eventTypeAttribute, AnalyzeAttribute, catalog, context |

## Connected Communities

- **Filin.Abstractions · CodeFixTestHelper** (7 cross-edges)
- **tests/Filin.Abstractions.Tests +7 dirs** (4 cross-edges)
- **Filin.Abstractions · GetString** (2 cross-edges)
- **gen/Filin.Generators · Add** (2 cross-edges)
- **Filin.Abstractions · FindSimilar** (1 cross-edges)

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
analyze(operation:"communities", id:"community-139")
explore(operation:"context", task:"understand Filin.Abstractions/gen · EventTypeNameValidation", format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
