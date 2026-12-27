---
name: gortex-gen-filin-generators-add
description: "Work in the gen/Filin.Generators · Add area — 289 symbols across 24 files (82% cohesion)"
---

# gen/Filin.Generators · Add

289 symbols | 24 files | 82% cohesion

## When to Use

Use this skill when working on files in:
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.DcbEventEmitter.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.Emitter.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.EventTagsEmitter.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.EventTagsParser.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.EventTypeNameComparer.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.EventTypesEmitter.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.EventTypesParser.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.MissingPartialReporter.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.QueryEmitter.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.QueryParser.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.TagTargetsParser.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CommandQueryEventTagAnalysis.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CommandQueryReferenceIndex.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/EventTypeCatalog.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/EventTypeDuplicateCatalog.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/EventTypeUsageCatalog.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/PartialTypeHelper.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/Specs/ObjectSpec.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/Specs/ObjectSpecComparer.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/Specs/SymbolFlag.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/Specs/TypeRef.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/Specs/TypeSpec.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/Specs/TypeSpecComparer.cs`

## Key Files

| File | Symbols |
|------|---------|
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.DcbEventEmitter.cs` | CodeGenerator, eventTags, tagTargets, Emit, eventTypes, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.Emitter.cs` | input, SanitizeIdentifierName |
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.EventTagsEmitter.cs` | withThis, targetType, GenerateClassHeirerarhy, tagTargets, eventTags, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.EventTagsParser.cs` | EventTagsParser, HashCode, token, Instance, Compare, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.EventTypeNameComparer.cs` | x, GetHashCode, y, Equals, EventTypeNameComparer, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.EventTypesEmitter.cs` | eventTypes, ctx, EmitEventTypes |
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.EventTypesParser.cs` | EventTypeFieldNameComparer, x, GetHashCode, y, EventTypesParser, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.MissingPartialReporter.cs` | hasQuery, Entry, metadataName, HasAttribute, queries, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.QueryEmitter.cs` | tagParameters, GenerateClassHeirerarhy, CreateQueryField, tagParameters, queryItems, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.QueryParser.cs` | GetHashCode, y, GetHashCode, obj, token, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.TagTargetsParser.cs` | syntaxValueProvider, Normalize, HasOwnGetTagsMethod, ShouldGenerateGetTags, ImplementsIWithQueryTags, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.cs` | ReportMissingPartials, EmitQueries, context, TagParam, input, ProjectorId.InMemoryOnly, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/CommandQueryEventTagAnalysis.cs` | isSource, VisitType, sourceProjectorsByState, queryTagParametersAttribute, projectorInterface, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/CommandQueryReferenceIndex.cs` | commandsByState, CollectTags, CommandQueryReferenceIndex.<init>, commandInterface, eventTagAttribute, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/EventTypeCatalog.cs` | canonicalName, Contains |
| `src/Filin.Abstractions/gen/Filin.Generators/EventTypeDuplicateCatalog.cs` | eventTypeAttribute, versionsByBaseName, typesByCanonicalName, counts, type, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/EventTypeUsageCatalog.cs` | canonicalName, Contains |
| `src/Filin.Abstractions/gen/Filin.Generators/PartialTypeHelper.cs` | IsPartial, type, token, type, token, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/Specs/ObjectSpec.cs` | DisplayParts, ObjectSpec, Type |
| `src/Filin.Abstractions/gen/Filin.Generators/Specs/ObjectSpecComparer.cs` | GetHashCode, Instance, y, ObjectSpecComparer, x, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/Specs/SymbolFlag.cs` | IsAbstract, Ok, IsStatic, SymbolFlag, IsImplicitlyDeclared |
| `src/Filin.Abstractions/gen/Filin.Generators/Specs/TypeRef.cs` | GetHashCode |
| `src/Filin.Abstractions/gen/Filin.Generators/Specs/TypeSpec.cs` | GetFlag, FullName, Accessibility, TypeSymbol, Flags, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/Specs/TypeSpecComparer.cs` | Equals, Instance, TypeSpecComparer, obj, GetHashCode, ... |

## Entry Points

- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.cs::CodeGenerator.Initialize`

## Connected Communities

- **Filin.Abstractions/gen · Constants** (7 cross-edges)
- **Filin.Abstractions/gen · EventTypeNameValidation** (3 cross-edges)
- **tests/Filin.Abstractions.Tests +7 dirs** (2 cross-edges)
- **gen/Filin.Generators · Convert** (1 cross-edges)
- **tests/Filin.Generators.Tests +14 dirs** (1 cross-edges)
- **gen/Filin.Generators · CollectSourceTags** (1 cross-edges)
- **gen/Filin.Generators · Decider** (1 cross-edges)
- **gen/Filin.Generators · ConvertCore** (1 cross-edges)
- **Filin.Abstractions · CommandQueryEventTagAnalysis** (1 cross-edges)
- **Filin.Abstractions · CodeFixTestHelper** (1 cross-edges)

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
analyze(operation:"communities", id:"community-144")
explore(operation:"context", task:"understand gen/Filin.Generators · Add", format:"gcx")
relations(operation:"usages", target:{symbol:"src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.cs::CodeGenerator.Initialize"}, format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
