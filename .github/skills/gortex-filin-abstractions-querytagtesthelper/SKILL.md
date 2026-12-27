---
name: gortex-filin-abstractions-querytagtesthelper
description: "Work in the Filin.Abstractions · QueryTagTestHelper area — 171 symbols across 20 files (75% cohesion)"
---

# Filin.Abstractions · QueryTagTestHelper

171 symbols | 20 files | 75% cohesion

## When to Use

Use this skill when working on files in:
- `src/Filin.Abstractions/gen/Filin.CodeFixes/DuplicateEventTypeCodeFixProvider.cs`
- `src/Filin.Abstractions/gen/Filin.CodeFixes/MissingProjectorQueryEventTypesCodeFixProvider.cs`
- `src/Filin.Abstractions/gen/Filin.CodeFixes/UnusedCommandQueryEventTagCodeFixProvider.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/DeciderAttributeCodeFixTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/DuplicateEventTypeCodeFixTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/FixAllGuardTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/InvalidEventTypeNameCodeFixTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/InvalidProjectorNameCodeFixTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/InvalidTagNameCodeFixTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/MissingPartialModifierCodeFixTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/MissingProjectorQueryEventTypesCodeFixTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/MissingQueryEventTypesCodeFixTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/ProjectorIdCodeFixTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryEventTypesCodeFixTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryTagCodeFixTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryTagTestHelper.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/UnusedCommandQueryEventTagCodeFixTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/UnusedCommandQueryEventTagCrossProjectGuardTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/UnusedCommandQueryEventTagGuardTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/UnusedEventTypeCodeFixTests.cs`

## Key Files

| File | Symbols |
|------|---------|
| `src/Filin.Abstractions/gen/Filin.CodeFixes/DuplicateEventTypeCodeFixProvider.cs` | GetFixAllProvider |
| `src/Filin.Abstractions/gen/Filin.CodeFixes/MissingProjectorQueryEventTypesCodeFixProvider.cs` | AddQueryEventTypesEquivalenceKey, GetFixAllProvider, MissingProjectorQueryEventTypesCodeFixProvider, FixableDiagnosticIds |
| `src/Filin.Abstractions/gen/Filin.CodeFixes/UnusedCommandQueryEventTagCodeFixProvider.cs` | UnusedCommandQueryEventTagCodeFixProvider, RemoveEventTagEquivalenceKey, ReplaceEventTagEquivalenceKeyPrefix, FixableDiagnosticIds, GetFixAllProvider |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/DeciderAttributeCodeFixTests.cs` | RemainingDiagnostics, FixResult, Text |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/DuplicateEventTypeCodeFixTests.cs` | document, ApplyFixAllAsync, RemainingDiagnostics, Text, diagnostics, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/FixAllGuardTests.cs` | scope, MissingQueryEventTypesFixAllProvider_AddQueryEventTypes_WorksAcrossScopes, QueryTagsFixAllProvider_RemovesUnmatchedTagAcrossScopes, scope, QueryTagParametersFixAllProvider_RemovesUnmatchedParameterAcrossScopes, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/InvalidEventTypeNameCodeFixTests.cs` | Text, RemainingDiagnostics |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/InvalidProjectorNameCodeFixTests.cs` | Text, RemainingDiagnostics |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/InvalidTagNameCodeFixTests.cs` | EmptyEventTag_OffersOnlyRemoveAction, GetDiagnosticsAsync, document |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/MissingPartialModifierCodeFixTests.cs` | Text, RemainingDiagnostics |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/MissingProjectorQueryEventTypesCodeFixTests.cs` | source, FixAll_AddsOneWildcardPerProjector, value, ApplyFixAsync, text, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/MissingQueryEventTypesCodeFixTests.cs` | CountOccurrences, MissingQueryEventTypesCodeFixTests, RemoveQueryAttribute_PreservesDocumentationAndOtherAttributes, ChangeQueryId_ReplacesExplicitArgument, AddEmptyQueryEventTypes_KeepsQueryTags, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/ProjectorIdCodeFixTests.cs` | Text, RemainingDiagnostics |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryEventTypesCodeFixTests.cs` | Text, RemainingDiagnostics |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryTagCodeFixTests.cs` | source, RemoveLastValue_RemovesWholeAttributeAndPreservesDocumentationAndOtherAttributes, QueryTagsCodeFixTests, source, RemoveLastValueInSharedAttributeList_KeepsOtherAttribute, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryTagTestHelper.cs` | analyzer, provider, diagnosticId, provider, NormalizeNewLines, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/UnusedCommandQueryEventTagCodeFixTests.cs` | FixAll_RemovesUnusedTagsAcrossDocument, workspace, QueryTagsOnly_OffersOnlyRemoval, State, FixableDiagnosticIdsAndFixAll_AreConfigured, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/UnusedCommandQueryEventTagCrossProjectGuardTests.cs` | ApplyActionAsync, CrossProjectDiagnostic_WithIncompleteProperties_OffersNoFix, generatedSource, CrossProjectFix_PropertyLevelDynamicTag_OffersReplacementAndReplacesAttribute, GeneratedGetTags, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/UnusedCommandQueryEventTagGuardTests.cs` | RemoveEventTagAsync_WhenAttributeCannotBeRemoved_ReturnsSameDocument |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/UnusedEventTypeCodeFixTests.cs` | Text, RemainingDiagnostics |

## Connected Communities

- **Filin.Abstractions · CreateDiagnosticAsync** (5 cross-edges)
- **tests/Filin.Abstractions.Tests +7 dirs** (5 cross-edges)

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
analyze(operation:"communities", id:"community-239")
explore(operation:"context", task:"understand Filin.Abstractions · QueryTagTestHelper", format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
