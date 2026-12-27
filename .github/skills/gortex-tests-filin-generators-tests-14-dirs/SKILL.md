---
name: gortex-tests-filin-generators-tests-14-dirs
description: "Work in the tests/Filin.Generators.Tests +14 dirs area — 571 symbols across 48 files (84% cohesion)"
---

# tests/Filin.Generators.Tests +14 dirs

571 symbols | 48 files | 84% cohesion

## When to Use

Use this skill when working on files in:
- `playground/DynamicProductPrice/DynamicProductPrice.Contract/UseCases/OrderProducts.cs`
- `playground/ProductReviews/ProductReviews.Contract/UseCases/PlaceOrder.cs`
- `playground/ProductReviews/ProductReviews/DomainEvents.cs`
- `src/Common/Text/ValueStringBuilder.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.EventTagsParser.cs`
- `src/Filin.Abstractions/src/DcbQuery.cs`
- `src/Filin.Abstractions/src/DcbQueryEnumerator.cs`
- `src/Filin.Abstractions/src/DcbQueryItem.cs`
- `src/Filin.Abstractions/src/EventType.cs`
- `src/Filin.Abstractions/src/EventTypeEnumerator.cs`
- `src/Filin.Abstractions/src/EventTypes.cs`
- `src/Filin.Abstractions/src/IProjector.cs`
- `src/Filin.Abstractions/src/Internal/EventTypesDebugView.cs`
- `src/Filin.Abstractions/src/Internal/TagsDebugView.cs`
- `src/Filin.Abstractions/src/Storage/AppendResultEnumerator.cs`
- `src/Filin.Abstractions/src/Tag.cs`
- `src/Filin.Abstractions/src/Tags.cs`
- `src/Filin.Abstractions/src/TagsEnumerator.cs`
- `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/DcbQueryItemTests.cs`
- `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/DcbQueryTests.cs`
- `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/EventTypeTests.cs`
- `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/EventTypesTests.cs`
- `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/TagTests.cs`
- `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/TagsTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/DcbEventGeneratorTests.DcbEvent_EventWithTagsAndCommand_GeneratesToDcbEventOverloads.verified.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTagGeneratorTests.EventTag_IWithQueryTags_GeneratesInstanceGetTagsMethod.verified.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTagGeneratorTests.ICommand_InheritedStaticOrPrivateGetTags_GeneratesGetTagsMethod.verified.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTagGeneratorTests.ICommand_MultiplePartialDeclarations_GeneratesSingleGetTagsMethod.verified.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTagGeneratorTests.ICommand_ParameterizedGetTags_GeneratesGetTagsMethod.verified.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTagGeneratorTests.ICommand_PartialBaseWithoutGetTags_GeneratesOnlyOnBase.verified.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTagGeneratorTests.ICommand_WithoutEventTag_GeneratesEmptyGetTagsMethod.verified.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTagGeneratorTests.IQuery_RecordStructWithoutEventTag_GeneratesEmptyGetTagsMethod.verified.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTagGeneratorTests.IQuery_StructWithoutEventTag_GeneratesEmptyGetTagsMethod.verified.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTagGeneratorTests.IQuery_WithoutEventTag_GeneratesEmptyGetTagsMethod.verified.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/GenerationOptionsGeneratorTests.GenerationOptions_CustomNames_UsesConfiguredRootNamespaceAndClassNames.verified.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/ProjectorIdGeneratorTests.ProjectorId_VersionsAndNestedTypes_GeneratesPropertiesAndManifest.verified.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryGeneratorTests.Query_EmptyQueryEventTypesOnly_GeneratesWildcardQuery.verified.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryGeneratorTests.Query_EventTypesOnly_GeneratesNonParametrizedQuery.verified.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryGeneratorTests.Query_TagParametersWithFrom_GeneratesMappedTags.verified.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryGeneratorTests.Query_TagParameters_GeneratesParametrizedQuery.verified.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryGeneratorTests.Query_TagsAndEventTypes_GeneratesQueryItems.verified.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryGeneratorTests.Query_WhitespaceAndEmptyValues_TrimsAndIgnoresValues.verified.cs`
- `src/Filin.EventStore.Postgres/src/DataFlow/AppendEventsBlock.cs`
- `src/Filin.EventStore.Postgres/src/EventStore.AsyncEnumerable.cs`
- `src/Filin.EventStore.Postgres/src/Internal/CacheKey.cs`
- `src/Filin.EventStore.Postgres/tests/CacheKeyTests.cs`
- `src/Filin.EventStore.Postgres/tests/PgCommandFactoryTests.cs`
- `src/Filin/tests/TestDomain.cs`

## Key Files

| File | Symbols |
|------|---------|
| `playground/DynamicProductPrice/DynamicProductPrice.Contract/UseCases/OrderProducts.cs` | GetTags |
| `playground/ProductReviews/ProductReviews.Contract/UseCases/PlaceOrder.cs` | GetTags |
| `playground/ProductReviews/ProductReviews/DomainEvents.cs` | GetTags, OrderPlaced, Lines, CustomerId |
| `src/Common/Text/ValueStringBuilder.cs` | MethodImpl |
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.EventTagsParser.cs` | y, HashCode, x |
| `src/Filin.Abstractions/src/DcbQuery.cs` | Count, other, other, CompareTo, items, ... |
| `src/Filin.Abstractions/src/DcbQueryEnumerator.cs` | ThrowInvalidOperationException, MoveNext, DoesNotReturn, _span, values, ... |
| `src/Filin.Abstractions/src/DcbQueryItem.cs` | other, MatchesEvent, DcbQueryItem.<init>, CompareTo, IsEmpty, ... |
| `src/Filin.Abstractions/src/EventType.cs` | obj, GetHashCode, UnsafeCreate, EventType.<init>, Equals, ... |
| `src/Filin.Abstractions/src/EventTypeEnumerator.cs` | values, Current, ThrowInvalidOperationException, _span, EventTypeEnumerator.<init>, ... |
| `src/Filin.Abstractions/src/EventTypes.cs` | ToSortedSet, IsEmpty, format, eventTypes, Equals, ... |
| `src/Filin.Abstractions/src/IProjector.cs` | GetQuery, tags, InMemoryOnly |
| `src/Filin.Abstractions/src/Internal/EventTypesDebugView.cs` | EventTypesDebugView, Items |
| `src/Filin.Abstractions/src/Internal/TagsDebugView.cs` | TagsDebugView, Items |
| `src/Filin.Abstractions/src/Storage/AppendResultEnumerator.cs` | value, pos, values, AppendResultEnumerator.<init>, Count, ... |
| `src/Filin.Abstractions/src/Tag.cs` | IsDefault, GetHashCode, Value, FromString, rawIdSpan, ... |
| `src/Filin.Abstractions/src/Tags.cs` | other, Tags.<init>, obj, tags, destination, ... |
| `src/Filin.Abstractions/src/TagsEnumerator.cs` | Current, ThrowInvalidOperationException, TagsEnumerator, _index, _span, ... |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/DcbQueryItemTests.cs` | Or_WithEventTypesSpan_ShouldMergeSortAndDeduplicateCorrectly, PrimaryConstructor_WithExplicitArgs_ShouldInitializeInCorrectOrder, And_WithTagsSpan_ShouldMergeSortAndDeduplicateCorrectly, DcbQueryItemTests, Constructor_EmptyCollections_ShouldCreateEmptyQueryItem, ... |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/DcbQueryTests.cs` | MatchesEvent_WhenNoItemsMatch_ShouldReturnFalse, CollectionExpression_WithBracketSyntax_ShouldCompileAndSortAutomated, MatchesEvent_WhenQueryIsEmpty_ShouldAlwaysReturnTrue, Equals_IdenticalCollections_ShouldReturnTrue, RelationalOperators_WithVariousQueries_ShouldEvaluateCorrectly, ... |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/EventTypeTests.cs` | EventType_FromString |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/EventTypesTests.cs` | Enumerator_CurrentBeforeMoveNext_ShouldThrowInvalidOperationException, EventTypesTests, CollectionExpression_WithBracketSyntax_ShouldCompileAndSortAutomated, ToString_WhenCollectionIsEmpty_ShouldReturnEmptyString, ToString_WithDefaultSeparator_ShouldJoinElementsWithCommaAndSpace, ... |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/TagTests.cs` | Tag_FromString, Tag_IUtf8SpanFormattable_TryFormat |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/TagsTests.cs` | TryFormat_WithInsufficientBuffer_ShouldReturnFalseAndNotCrash, ToString_WithCustomFormatterProvider_ShouldDelegeteToCustomFormatter, Contains_OnEmptyCollection_ShouldReturnFalse, Contains_WhenTagDoesNotExist_ShouldReturnFalse, ToString_WithDefaultSeparator_ShouldJoinElementsWithStrictComma, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/DcbEventGeneratorTests.DcbEvent_EventWithTagsAndCommand_GeneratesToDcbEventOverloads.verified.cs` | RentBike, GetTags |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTagGeneratorTests.EventTag_IWithQueryTags_GeneratesInstanceGetTagsMethod.verified.cs` | RegisterStudent, GetTags |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTagGeneratorTests.ICommand_InheritedStaticOrPrivateGetTags_GeneratesGetTagsMethod.verified.cs` | DerivedFromStaticBase, GetTags, DerivedFromPrivateBase, GetTags |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTagGeneratorTests.ICommand_MultiplePartialDeclarations_GeneratesSingleGetTagsMethod.verified.cs` | GetTags, SplitCommand |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTagGeneratorTests.ICommand_ParameterizedGetTags_GeneratesGetTagsMethod.verified.cs` | CommandWithOverload, GetTags |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTagGeneratorTests.ICommand_PartialBaseWithoutGetTags_GeneratesOnlyOnBase.verified.cs` | GetTags, BaseCommand |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTagGeneratorTests.ICommand_WithoutEventTag_GeneratesEmptyGetTagsMethod.verified.cs` | GetTags, PingCommand |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTagGeneratorTests.IQuery_RecordStructWithoutEventTag_GeneratesEmptyGetTagsMethod.verified.cs` | GetTags, PingRecordQuery |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTagGeneratorTests.IQuery_StructWithoutEventTag_GeneratesEmptyGetTagsMethod.verified.cs` | GetTags, PingQuery |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTagGeneratorTests.IQuery_WithoutEventTag_GeneratesEmptyGetTagsMethod.verified.cs` | GetActiveStudents, GetTags |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/GenerationOptionsGeneratorTests.GenerationOptions_CustomNames_UsesConfiguredRootNamespaceAndClassNames.verified.cs` | GetTags, CustomCommand |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/ProjectorIdGeneratorTests.ProjectorId_VersionsAndNestedTypes_GeneratesPropertiesAndManifest.verified.cs` | FilinGeneratorsTestsSampleProjectorsTypeManifestProvider |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryGeneratorTests.Query_EmptyQueryEventTypesOnly_GeneratesWildcardQuery.verified.cs` | CreateProjectionIdCore, sourceTagParam, targetTagParam, GetQuery, QueriesGenerated, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryGeneratorTests.Query_EventTypesOnly_GeneratesNonParametrizedQuery.verified.cs` | queryTagParams, queryParts, targetTagParam, queryTagParams, sourceTagParam, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryGeneratorTests.Query_TagParametersWithFrom_GeneratesMappedTags.verified.cs` | ProjectorWithFrom, tag, CreateProjectionIdCore, tags, QueryTagParams, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryGeneratorTests.Query_TagParameters_GeneratesParametrizedQuery.verified.cs` | sourceTagParam, WriteTagParam, QueryTagParams, tag, projectorId, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryGeneratorTests.Query_TagsAndEventTypes_GeneratesQueryItems.verified.cs` | tags, sourceTagParam, ProjectorId, ConfigureInner, queryTagParams, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryGeneratorTests.Query_WhitespaceAndEmptyValues_TrimsAndIgnoresValues.verified.cs` | CreateQueryCore, sourceTagParam, queryTagParams, QueryTagParams, tags, ... |
| `src/Filin.EventStore.Postgres/src/DataFlow/AppendEventsBlock.cs` | count, expectedCount, ThrowUnexpectedRowsCount |
| `src/Filin.EventStore.Postgres/src/EventStore.AsyncEnumerable.cs` | ordinals, reader, GetTags |
| `src/Filin.EventStore.Postgres/src/Internal/CacheKey.cs` | MAX_SIZE, dcbEvents, dcbEvent, queryKey, TotalBytes, ... |
| `src/Filin.EventStore.Postgres/tests/CacheKeyTests.cs` | Equals_AndHashCode_IdenticalPayloads_ReturnsTrueAndMatchingHashes, Equals_WithStandardObjectOverload_ValidatesCorrectly, TryCreate_WhenSizeExceedsMaximum16Bytes_ReturnsFalseAndDefaultKey, TryCreate_WithOnlyQuery_ReturnsTrueAndZeroEventsCount, TryCreate_WithCollectionAndQuery_ReturnsTrueAndSavesAllEventTags, ... |
| `src/Filin.EventStore.Postgres/tests/PgCommandFactoryTests.cs` | CreateReadEventsCommand_WithWildcardQueryItems_GeneratesEmptyArrayTypes, _serializer, CreateAppendEventsCommand_WhenSingleEvent_DelegatesToSingleEventCommand, CreateReadEventsCommand_EmptyQuery_VerifiesParametersAndLimitPlaceholder, CreateAppendEventsCommand_MultipleEvents_FastPath_GeneratesBatchSql, ... |
| `src/Filin/tests/TestDomain.cs` | QueryFactory, GetTags, GetTags, InMemoryOnly |

## Connected Communities

- **gen/Filin.Generators · Add** (2 cross-edges)
- **tests/Filin.Abstractions.Tests +7 dirs** (1 cross-edges)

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
analyze(operation:"communities", id:"community-263")
explore(operation:"context", task:"understand tests/Filin.Generators.Tests +14 dirs", format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
