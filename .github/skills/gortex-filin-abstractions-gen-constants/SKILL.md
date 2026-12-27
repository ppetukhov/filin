---
name: gortex-filin-abstractions-gen-constants
description: "Work in the Filin.Abstractions/gen · Constants area — 152 symbols across 15 files (76% cohesion)"
---

# Filin.Abstractions/gen · Constants

152 symbols | 15 files | 76% cohesion

## When to Use

Use this skill when working on files in:
- `src/Filin.Abstractions/gen/Filin.CodeFixes/UnusedCommandQueryEventTagCodeFixProvider.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.DcbEventEmitter.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.DeciderEmitter.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.Emitter.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.EventTagsEmitter.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.EventTypesEmitter.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.ProjectorIdEmitter.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.QueryEmitter.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/Constants.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/InvalidTagNameAnalyzer.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/MissingProjectorQueryEventTypesAnalyzer.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/MissingQueryEventTypesAnalyzer.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/QueryTagParametersAnalyzer.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/QueryTagsAnalyzer.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/UnusedCommandQueryEventTagAnalyzer.cs`

## Key Files

| File | Symbols |
|------|---------|
| `src/Filin.Abstractions/gen/Filin.CodeFixes/UnusedCommandQueryEventTagCodeFixProvider.cs` | replacement, targetExpression, cancellationToken, ReplaceEventTagAsync, document, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.DcbEventEmitter.cs` | ToDcbEventMethodIdentifierToken, _generatedExtensionsClassNameSyntax, targetType, hasEventTags, targetType, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.DeciderEmitter.cs` | _namespaceMetadata |
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.Emitter.cs` | EventTypeClassTypeSyntax, QueriesGeneratedToken, Emitter, SanitizeIdentifierRegex, options, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.EventTagsEmitter.cs` | eventTags, CreateGetEventTagsMethod, _tagsGeneratedExtensionsClassNameSyntax, CreateGetEventTagMethod, tag, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.EventTypesEmitter.cs` | CreateEventTypeField, accessibility, EventTypesGeneratedSyntax, fieldName, eventType, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.ProjectorIdEmitter.cs` | _namespaceMetadata, InMemoryOnlyIdentifierToken |
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.QueryEmitter.cs` | IsMatchTagParamToken, CreateQueryCoreToken, CreateProjectionIdCoreSyntax, ImmutableArrayTagParameterTypeSyntax, GetQueryMethod, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/Constants.cs` | ProjectionIdTypeFullName, ToDcbEventMethod, EventTagAttribute, GetProjectionIdMethod, VersionSeparator, ..., InMemoryOnlyProperty |
| `src/Filin.Abstractions/gen/Filin.Generators/InvalidTagNameAnalyzer.cs` | context, Initialize |
| `src/Filin.Abstractions/gen/Filin.Generators/MissingProjectorQueryEventTypesAnalyzer.cs` | context, Initialize |
| `src/Filin.Abstractions/gen/Filin.Generators/MissingQueryEventTypesAnalyzer.cs` | Initialize, context |
| `src/Filin.Abstractions/gen/Filin.Generators/QueryTagParametersAnalyzer.cs` | context, Initialize |
| `src/Filin.Abstractions/gen/Filin.Generators/QueryTagsAnalyzer.cs` | context, Initialize |
| `src/Filin.Abstractions/gen/Filin.Generators/UnusedCommandQueryEventTagAnalyzer.cs` | context, Initialize |

## Entry Points

- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.QueryEmitter.cs::QueryEmitter.CreateProjectionIdCore`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.QueryEmitter.cs::QueryEmitter.CreateQueryCoreMethod`

## Connected Communities

- **Filin.Abstractions · CodeFixTestHelper** (3 cross-edges)
- **gen/Filin.Generators · Add** (2 cross-edges)
- **Filin.Abstractions · CommandQueryEventTagAnalysis** (2 cross-edges)
- **Filin.Abstractions · AnalyzeType** (1 cross-edges)
- **Filin.Abstractions · QueryEventTypeSelection_Resolve…** (1 cross-edges)
- **Filin.Abstractions · GetString** (1 cross-edges)
- **Filin.Abstractions · CollectedSourceTags_HandleAttri…** (1 cross-edges)
- **gen/Filin.Generators · AnalyzeAttribute** (1 cross-edges)
- **gen/Filin.Generators · AnalyzeSymbol · MissingProjectorQueryEventTypesAnalyzer** (1 cross-edges)
- **gen/Filin.CodeFixes · TryRemoveAttributeFromRoot** (1 cross-edges)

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
analyze(operation:"communities", id:"community-143")
explore(operation:"context", task:"understand Filin.Abstractions/gen · Constants", format:"gcx")
relations(operation:"usages", target:{symbol:"src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.QueryEmitter.cs::QueryEmitter.CreateProjectionIdCore"}, format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
