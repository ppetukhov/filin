---
name: gortex-tests-filin-generators-tests-9-dirs
description: "Work in the tests/Filin.Generators.Tests +9 dirs area — 162 symbols across 31 files (72% cohesion)"
---

# tests/Filin.Generators.Tests +9 dirs

162 symbols | 31 files | 72% cohesion

## When to Use

Use this skill when working on files in:
- `playground/DynamicProductPrice/DynamicProductPrice.Contract/UseCases/GetAllOrders.cs`
- `playground/DynamicProductPrice/DynamicProductPrice.Contract/UseCases/GetAllProducts.cs`
- `playground/DynamicProductPrice/DynamicProductPrice.Contract/UseCases/GetOrder.cs`
- `playground/DynamicProductPrice/DynamicProductPrice.Contract/UseCases/GetProduct.cs`
- `playground/LibraryLoans/LibraryLoans.Contract/UseCases/GetAllBooks.cs`
- `playground/LibraryLoans/LibraryLoans.Contract/UseCases/GetAllCopies.cs`
- `playground/LibraryLoans/LibraryLoans.Contract/UseCases/GetAllMembers.cs`
- `playground/LibraryLoans/LibraryLoans.Contract/UseCases/GetBook.cs`
- `playground/LibraryLoans/LibraryLoans.Contract/UseCases/GetMember.cs`
- `playground/OptInToken/OptInToken.Contract/UseCases/GetAllOptIns.cs`
- `playground/OptInToken/OptInToken.Contract/UseCases/GetOptIn.cs`
- `samples/QuickStart/QuickStart.Domain/UseCases.cs`
- `src/Filin.Abstractions/src/DcbEvent.cs`
- `src/Filin.Abstractions/src/DecideResult.cs`
- `src/Filin.Abstractions/src/DecideResultEnumerator.cs`
- `src/Filin.Abstractions/src/IQuery.cs`
- `src/Filin.Abstractions/src/IWithQueryTags.cs`
- `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/DecideResultTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/DcbEventGeneratorTests.DcbEvent_EventWithEventTagAndManualGetTags_SkipsTagExtensions.verified.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/DcbEventGeneratorTests.DcbEvent_EventWithManualGetTagsAndNoEventTag_GeneratesMergedTags.verified.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/DcbEventGeneratorTests.DcbEvent_EventWithTagsAndCommand_GeneratesToDcbEventOverloads.verified.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/DcbEventGeneratorTests.DcbEvent_EventWithoutTags_GeneratesTagsPassthrough.verified.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTypeGeneratorTests.EventType_DuplicateEventTypeName_UsesSingleGeneratedField.verified.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTypeGeneratorTests.EventType_SpacesAtAndVersionSuffix_PreservesNamesAndSkipsInvalidSuffix.verified.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTypeGeneratorTests.EventType_VersionsAndNestedTypes_GeneratesEventTypesAndManifest.verified.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTypeGeneratorTests.EventType_WhitespaceAndSpecialCharacters_PreservesInternalWhitespaceAndSkipsInvalidNames.verified.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/GenerationOptionsGeneratorTests.GenerationOptions_CustomNames_UsesConfiguredRootNamespaceAndClassNames.verified.cs`
- `src/Filin.EventStore.Postgres/tests/AppendEventsBlockTests.cs`
- `src/Filin.EventStore.Postgres/tests/Internal/AppendBlockTestContext.cs`
- `src/Filin.EventStore.Postgres/tests/Internal/AppendBlockTestDbCommandFactory.cs`
- `src/Filin/tests/TestSupport.cs`

## Key Files

| File | Symbols |
|------|---------|
| `playground/DynamicProductPrice/DynamicProductPrice.Contract/UseCases/GetAllOrders.cs` | GetAllOrders |
| `playground/DynamicProductPrice/DynamicProductPrice.Contract/UseCases/GetAllProducts.cs` | GetAllProducts |
| `playground/DynamicProductPrice/DynamicProductPrice.Contract/UseCases/GetOrder.cs` | OrderId, GetOrder |
| `playground/DynamicProductPrice/DynamicProductPrice.Contract/UseCases/GetProduct.cs` | GetProduct, ProductId |
| `playground/LibraryLoans/LibraryLoans.Contract/UseCases/GetAllBooks.cs` | GetAllBooks |
| `playground/LibraryLoans/LibraryLoans.Contract/UseCases/GetAllCopies.cs` | GetAllCopies |
| `playground/LibraryLoans/LibraryLoans.Contract/UseCases/GetAllMembers.cs` | GetAllMembers |
| `playground/LibraryLoans/LibraryLoans.Contract/UseCases/GetBook.cs` | GetBook, BookId |
| `playground/LibraryLoans/LibraryLoans.Contract/UseCases/GetMember.cs` | MemberId, GetMember |
| `playground/OptInToken/OptInToken.Contract/UseCases/GetAllOptIns.cs` | GetAllOptIns |
| `playground/OptInToken/OptInToken.Contract/UseCases/GetOptIn.cs` | EmailAddress, GetOptIn, Otp |
| `samples/QuickStart/QuickStart.Domain/UseCases.cs` | GetActiveCourses |
| `src/Filin.Abstractions/src/DcbEvent.cs` | Tags, DcbEvent, EventType, Payload |
| `src/Filin.Abstractions/src/DecideResult.cs` | events, @event, Success, events, DecideResult.<init>, ... |
| `src/Filin.Abstractions/src/DecideResultEnumerator.cs` | values, DecideResultEnumerator.<init> |
| `src/Filin.Abstractions/src/IQuery.cs` | TProjection, IQuery |
| `src/Filin.Abstractions/src/IWithQueryTags.cs` | IWithQueryTags |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/DecideResultTests.cs` | SubmissionEntry_Constructor_Throw_ArgumentNullExecption, SubmissionEntry_Constructor_One_DcbEvent, DecideResultTests, SubmissionEntry_Constructor_Some_DcbEvents |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/DcbEventGeneratorTests.DcbEvent_EventWithEventTagAndManualGetTags_SkipsTagExtensions.verified.cs` | evt, evt, ToDcbEvent, command, tags, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/DcbEventGeneratorTests.DcbEvent_EventWithManualGetTagsAndNoEventTag_GeneratesMergedTags.verified.cs` | ToDcbEvent, evt, tags, command, evt, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/DcbEventGeneratorTests.DcbEvent_EventWithTagsAndCommand_GeneratesToDcbEventOverloads.verified.cs` | command, ToDcbEvent, tags, ToDcbEvent, evt, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/DcbEventGeneratorTests.DcbEvent_EventWithoutTags_GeneratesTagsPassthrough.verified.cs` | evt, tags, command, evt, ToDcbEvent, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTypeGeneratorTests.EventType_DuplicateEventTypeName_UsesSingleGeneratedField.verified.cs` | evt, ToDcbEvent, command, tags, ToDcbEvent, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTypeGeneratorTests.EventType_SpacesAtAndVersionSuffix_PreservesNamesAndSkipsInvalidSuffix.verified.cs` | evt, command, evt, evt, tags, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTypeGeneratorTests.EventType_VersionsAndNestedTypes_GeneratesEventTypesAndManifest.verified.cs` | tags, tags, ToDcbEvent, ToDcbEvent, tags, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTypeGeneratorTests.EventType_WhitespaceAndSpecialCharacters_PreservesInternalWhitespaceAndSkipsInvalidNames.verified.cs` | tags, evt, command, ToDcbEvent, ToDcbEvent, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/GenerationOptionsGeneratorTests.GenerationOptions_CustomNames_UsesConfiguredRootNamespaceAndClassNames.verified.cs` | _, CustomEventTypeExtensions, command, ToDcbEvent, GetEventType, ... |
| `src/Filin.EventStore.Postgres/tests/AppendEventsBlockTests.cs` | AppendEvent_WhenSuccess_ReturnsSequencedEventResult, ExecuteAsync_WhenGenericExceptionThrown_SetsExceptionOnContext, AppendEvents_BatchSuccess_ReturnsAllSequencedEvents, _commandFactory, AppendEvents_WhenPartialRowsReturned_SetsExceptionOnContext, ... |
| `src/Filin.EventStore.Postgres/tests/Internal/AppendBlockTestContext.cs` | AppendBlockTestContext, Exception, Tcs, IsCanceled, CancellationToken |
| `src/Filin.EventStore.Postgres/tests/Internal/AppendBlockTestDbCommandFactory.cs` | appendCondition, events, CreateAppendEventsCommand |
| `src/Filin/tests/TestSupport.cs` | Requests, _requests |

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
analyze(operation:"communities", id:"community-251")
explore(operation:"context", task:"understand tests/Filin.Generators.Tests +9 dirs", format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
