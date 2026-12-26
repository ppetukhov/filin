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
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.EventTagsParser.cs` | y, x, HashCode |
| `src/Filin.Abstractions/src/DcbQuery.cs` | items, item, GetHashCode, Create, Count, ... |
| `src/Filin.Abstractions/src/DcbQueryEnumerator.cs` | DoesNotReturn, DcbQueryEnumerator, DcbQueryEnumerator.<init>, _span, Current, ... |
| `src/Filin.Abstractions/src/DcbQueryItem.cs` | GetHashCode, other, other, other, MatchesEvent, ... |
| `src/Filin.Abstractions/src/EventType.cs` | name, hash, _value, EventType.<init>, ToString, ... |
| `src/Filin.Abstractions/src/EventTypeEnumerator.cs` | EventTypeEnumerator.<init>, MoveNext, values, EventTypeEnumerator, _index, ... |
| `src/Filin.Abstractions/src/EventTypes.cs` | eventTypes, Equals, formatProvider, EventTypes, format, ... |
| `src/Filin.Abstractions/src/IProjector.cs` | tags, GetQuery |
| `src/Filin.Abstractions/src/Internal/EventTypesDebugView.cs` | Items, EventTypesDebugView |
| `src/Filin.Abstractions/src/Internal/TagsDebugView.cs` | Items, TagsDebugView |
| `src/Filin.Abstractions/src/Storage/AppendResultEnumerator.cs` | ts, values, pos, Count, AppendResultEnumerator.<init>, ... |
| `src/Filin.Abstractions/src/Tag.cs` | FromIdSpan, Hash, Equals, AsSpan, Tag, ... |
| `src/Filin.Abstractions/src/Tags.cs` | GetEnumerator, Tags, tags, Equals, CompareTo, ... |
| `src/Filin.Abstractions/src/TagsEnumerator.cs` | values, MoveNext, TagsEnumerator.<init>, ThrowInvalidOperationException, _index, ... |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/DcbQueryItemTests.cs` | And_WithTagsSpan_ShouldMergeSortAndDeduplicateCorrectly, PrimaryConstructor_WithExplicitArgs_ShouldInitializeInCorrectOrder, Or_WithEventTypesSpan_ShouldMergeSortAndDeduplicateCorrectly, Constructor_EmptyCollections_ShouldCreateEmptyQueryItem, DcbQueryItemTests, ... |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/DcbQueryTests.cs` | Or_WithSingleQueryItem_ShouldAppendAndOptimizeCorrectly, Contains_WhenItemExists_ShouldReturnTrue, RelationalOperators_WithVariousQueries_ShouldEvaluateCorrectly, Or_WithCompositeQuery_ShouldMergeMonolithicallyAndGroupTags, DcbQueryTests, ... |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/EventTypeTests.cs` | EventType_FromString |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/EventTypesTests.cs` | CollectionExpression_WithBracketSyntax_ShouldCompileAndSortAutomated, ToString_WithExtremeLengthExceeding256Chars_ShouldFallbackToPoolAndFormatFlawlessly, TryFormat_WithInsufficientBuffer_ShouldReturnFalseAndCleanBytes, RelationalOperators_WithVariousCollections_ShouldEvaluateCorrectly, Constructor_SingleElement_ShouldInitializeCorrectly, ... |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/TagTests.cs` | Tag_FromString, Tag_IUtf8SpanFormattable_TryFormat |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/TagsTests.cs` | Add_CollectionWithCollection_ShouldMergeSortAndDeduplicate, Add_WithCollectionExpression_ShouldMergeCorrectlyViaCollectionBuilder, TagsTests, Contains_OnEmptyCollection_ShouldReturnFalse, Contains_WhenTagDoesNotExist_ShouldReturnFalse, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/DcbEventGeneratorTests.DcbEvent_EventWithTagsAndCommand_GeneratesToDcbEventOverloads.verified.cs` | RentBike, GetTags |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTagGeneratorTests.EventTag_IWithQueryTags_GeneratesInstanceGetTagsMethod.verified.cs` | GetTags, RegisterStudent |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTagGeneratorTests.ICommand_InheritedStaticOrPrivateGetTags_GeneratesGetTagsMethod.verified.cs` | GetTags, DerivedFromStaticBase, GetTags, DerivedFromPrivateBase |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTagGeneratorTests.ICommand_MultiplePartialDeclarations_GeneratesSingleGetTagsMethod.verified.cs` | GetTags, SplitCommand |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTagGeneratorTests.ICommand_ParameterizedGetTags_GeneratesGetTagsMethod.verified.cs` | GetTags, CommandWithOverload |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTagGeneratorTests.ICommand_PartialBaseWithoutGetTags_GeneratesOnlyOnBase.verified.cs` | GetTags, BaseCommand |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTagGeneratorTests.ICommand_WithoutEventTag_GeneratesEmptyGetTagsMethod.verified.cs` | GetTags, PingCommand |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTagGeneratorTests.IQuery_RecordStructWithoutEventTag_GeneratesEmptyGetTagsMethod.verified.cs` | PingRecordQuery, GetTags |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTagGeneratorTests.IQuery_StructWithoutEventTag_GeneratesEmptyGetTagsMethod.verified.cs` | GetTags, PingQuery |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTagGeneratorTests.IQuery_WithoutEventTag_GeneratesEmptyGetTagsMethod.verified.cs` | GetTags, GetActiveStudents |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/GenerationOptionsGeneratorTests.GenerationOptions_CustomNames_UsesConfiguredRootNamespaceAndClassNames.verified.cs` | GetTags, CustomCommand |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/ProjectorIdGeneratorTests.ProjectorId_VersionsAndNestedTypes_GeneratesPropertiesAndManifest.verified.cs` | FilinGeneratorsTestsSampleProjectorsTypeManifestProvider |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryGeneratorTests.Query_EmptyQueryEventTypesOnly_GeneratesWildcardQuery.verified.cs` | _, sourceTagParam, GetQuery, targetTagParam, GetProjectionId, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryGeneratorTests.Query_EventTypesOnly_GeneratesNonParametrizedQuery.verified.cs` | WriteTagParam, tags, ProjectorWithoutTags, tag, Query, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryGeneratorTests.Query_TagParametersWithFrom_GeneratesMappedTags.verified.cs` | tag, ProjectorId, QueryTagParams, CreateQueryCore, WriteTagParam, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryGeneratorTests.Query_TagParameters_GeneratesParametrizedQuery.verified.cs` | CreateQueryCore, options, ProjectorWithTagParameters, queryParts, tags, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryGeneratorTests.Query_TagsAndEventTypes_GeneratesQueryItems.verified.cs` | ConfigureInner, tag, targetTagParam, projectorId, IsMatchTagParam, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryGeneratorTests.Query_WhitespaceAndEmptyValues_TrimsAndIgnoresValues.verified.cs` | CreateQueryCore, queryTagParams, destination, ConfigureInner, tagParam, ... |
| `src/Filin.EventStore.Postgres/src/DataFlow/AppendEventsBlock.cs` | expectedCount, count, ThrowUnexpectedRowsCount |
| `src/Filin.EventStore.Postgres/src/EventStore.AsyncEnumerable.cs` | ordinals, GetTags, reader |
| `src/Filin.EventStore.Postgres/src/Internal/CacheKey.cs` | failIfMatchQuery, FailIfMatch, payload, _buffer, TotalBytes, ... |
| `src/Filin.EventStore.Postgres/tests/CacheKeyTests.cs` | TryCreate_WhenSizeExceedsMaximum16Bytes_ReturnsFalseAndDefaultKey, Equals_WithStandardObjectOverload_ValidatesCorrectly, Equals_AndHashCode_IdenticalPayloads_ReturnsTrueAndMatchingHashes, TryCreate_WithOnlyQuery_ReturnsTrueAndZeroEventsCount, CacheKeyTests, ... |
| `src/Filin.EventStore.Postgres/tests/PgCommandFactoryTests.cs` | CreateAppendEventsCommand_MultipleEvents_FastPath_GeneratesBatchSql, CreateAppendEventsCommand_MultipleEvents_SlowPath_GeneratesDynamicSql, _serializer, CreateLargeTagsCollection, CreateAppendEventCommand_SetsExpectedNpgsqlParameterTypes, ... |
| `src/Filin/tests/TestDomain.cs` | GetTags, GetTags, QueryFactory |

## Connected Communities

- **gen/Filin.Generators · Add** (2 cross-edges)
- **tests/Filin.Abstractions.Tests +8 dirs** (1 cross-edges)

## How to Explore

```
analyze(operation:"communities", id:"community-261")
explore(operation:"context", task:"understand tests/Filin.Generators.Tests +14 dirs", format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
