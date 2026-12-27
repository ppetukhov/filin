---
name: gortex-tests-filin-generators-tests-4-dirs
description: "Work in the tests/Filin.Generators.Tests +4 dirs area — 515 symbols across 37 files (81% cohesion)"
---

# tests/Filin.Generators.Tests +4 dirs

515 symbols | 37 files | 81% cohesion

## When to Use

Use this skill when working on files in:
- `eng/Release.Automation/tests/ChangelogManagerTests.cs`
- `eng/Release.Automation/tests/ReleaseChannelExtensionsTests.cs`
- `eng/Release.Automation/tests/VersionBumpProcessorTests.cs`
- `eng/Release.Automation/tests/VersionsPropsDocumentTests.cs`
- `src/Filin.Abstractions/src/EventPosition.cs`
- `src/Filin.Abstractions/src/EventType.cs`
- `src/Filin.Abstractions/src/IdSpan.cs`
- `src/Filin.Abstractions/src/ProjectionId.cs`
- `src/Filin.Abstractions/src/ProjectorId.cs`
- `src/Filin.Abstractions/src/Tag.cs`
- `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/EventPositionTests.cs`
- `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/EventTypeTests.cs`
- `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/EventTypesTests.cs`
- `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/IdSpanTests.cs`
- `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/ProjectionIdTests.cs`
- `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/ProjectorIdTests.cs`
- `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/StableHashTests.cs`
- `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/TagTests.cs`
- `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/TagsTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/CatalogEdgeTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/CommandQueryEventTagAnalysisTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTypeCatalogTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTypeNameValidationEdgeTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTypeNameValidationTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/InvalidEventTypeNameCodeFixTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/MissingPartialModifierCodeFixTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/MissingProjectorQueryEventTypesCodeFixTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/ProjectorIdCodeFixGuardTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/ProjectorIdCodeFixTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/ProjectorNameValidationTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryEventTypesCodeFixTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryTagCodeFixTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/TagNameValidationTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/UnusedCommandQueryEventTagAnalyzerTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/UnusedCommandQueryEventTagCodeFixTests.cs`
- `src/Filin/tests/TestDomain.cs`
- `src/Filin/tests/TestSupport.cs`

## Key Files

| File | Symbols |
|------|---------|
| `eng/Release.Automation/tests/ChangelogManagerTests.cs` | InlineData, Theory |
| `eng/Release.Automation/tests/ReleaseChannelExtensionsTests.cs` | IsExplicitRelease_ShouldReturnExpectedResult_ForGivenReleaseChannel, expectedResult, ReleaseChannelExtensionsTests, channel |
| `eng/Release.Automation/tests/VersionBumpProcessorTests.cs` | diffLine, expectedPackage, GetChangedPackageNames_ShouldExtractPackageNamesFromDiffText |
| `eng/Release.Automation/tests/VersionsPropsDocumentTests.cs` | version, projectName, projectName, GetVersionXmlTagName_ShouldFormatProjectNameToXmlTag, TrySetVersion_ShouldThrowArgumentException_WhenInputsAreNullOrWhitespace, ... |
| `src/Filin.Abstractions/src/EventPosition.cs` | CompareTo, other |
| `src/Filin.Abstractions/src/EventType.cs` | format, formatProvider, ToString |
| `src/Filin.Abstractions/src/IdSpan.cs` | charsWritten, formatProvider, hash, id, destination, ... |
| `src/Filin.Abstractions/src/ProjectionId.cs` | Key, bytesWritten, projectorId, tuple, Equals, ... |
| `src/Filin.Abstractions/src/ProjectorId.cs` | Hash, Equals, IsDefault, rawIdSpan, obj, ... |
| `src/Filin.Abstractions/src/Tag.cs` | other, ToString, formatProvider, format, ToString, ... |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/EventPositionTests.cs` | EventPosition_ISpanFormattable_TryFormat, EventPositionTests, EventPosition_As_Default, EventPosition_IUtf8SpanFormattable_TryFormat_Return_False_When_Small_Destination_Size, EventPosition_IUtf8SpanFormattable_TryFormat_Return_True_With_FormatProvider, ... |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/EventTypeTests.cs` | format, EventType_ISpanFormattable_TryFormat_Return_True_When_IsDefault, EventType_ISpanFormattable_TryFormat_Return_False_With_Format_Return_False_When_Small_Destination_Size, expectedString, EventType_Value_Not_Null_When_IsDefault, ... |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/EventTypesTests.cs` | Indexer_InvalidIndexOnEmptyCollection_ShouldThrowArgumentOutOfRangeException, index |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/IdSpanTests.cs` | TextWithExpectedHash, IdSpan_IUtf8SpanFormattable_TryFormat_Return_False_When_Small_Destination_Size, destinationCharsCount, expectedString, expectedHash, ... |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/ProjectionIdTests.cs` | projectorIdX, keyY, keyX, _, formatProvider, ... |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/ProjectorIdTests.cs` | ProjectorId_ISpanFormattable_TryFormat_Return_True_With_FormatProvider, format, valueX, ProjectorId_FromIdentity, valueY, ... |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/StableHashTests.cs` | value, expectedHash, NullOrEmptyStringWithExpectedHash, TextWithExpectedHash, StableHash_ComputeHash_From_Bytes, ... |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/TagTests.cs` | FormatWithFormatProviderAndExpectedString, nameY, Tag_Equals_Return_False, destinationCharsCount, Tag_ToString_Return_Original_String, ... |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/TagsTests.cs` | index, Indexer_IndexOutOfBounds_ShouldThrowArgumentOutOfRangeException, Indexer_InvalidIndexOnEmptyCollection_ShouldThrowArgumentOutOfRangeException, index |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/CatalogEdgeTests.cs` | expected, HasVersionSuffix_HandlesShortAndNullNames, name |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/CommandQueryEventTagAnalysisTests.cs` | IsTagUsed_MatchesDynamicAndFixedTags, isDynamic, expected, sourceTag, tag |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTypeCatalogTests.cs` | GetBaseName_ParsesOnlyValidUnsignedVersionSuffix, expected, eventType |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTypeNameValidationEdgeTests.cs` | EventTypeNameValidationEdgeTests, expected, name, HasVersionSuffix_HandlesShortAndNullNames |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTypeNameValidationTests.cs` | expectedVersion, expected, IsValidName_ValidatesCharactersAndWhitespace, expectedVersionText, TryParseVersionSuffix_ParsesTrailingVersion, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/InvalidEventTypeNameCodeFixTests.cs` | cultureName, expectedRemoveTitle, expectedReplaceTitle, expectedMoveTitle, FixTitles_AreLocalizedWithEnglishFallback |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/MissingPartialModifierCodeFixTests.cs` | cultureName, expectedTitle, FixTitle_IsLocalizedWithEnglishFallback |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/MissingProjectorQueryEventTypesCodeFixTests.cs` | expectedTitle, FixTitle_IsLocalizedWithEnglishFallback, cultureName |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/ProjectorIdCodeFixGuardTests.cs` | typeName, GetProjectorName_TrimsProjectorAndStateSuffixes, expectedName |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/ProjectorIdCodeFixTests.cs` | projectMethod, ImplementFix_DoesNotOfferAction_ForInvalidProjectMethod |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/ProjectorNameValidationTests.cs` | name, IsValidProjectorName_ValidatesVersionSuffixOnlyWhenVersionIsOmitted, ProjectorNameValidationTests, SanitizeProjectorName_RemovesForbiddenCharactersAndWhitespace, expected, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryEventTypesCodeFixTests.cs` | FixTitles_AreLocalizedWithEnglishFallback, expectedRemoveTitle, expectedReplaceTitle, cultureName |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryTagCodeFixTests.cs` | cultureName, expectedTitle, expectedTitle, FixTitle_IsLocalizedWithEnglishFallback, FixTitle_IsLocalizedWithEnglishFallback, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/TagNameValidationTests.cs` | TagNameValidationTests, name, SanitizeTagName_RemovesForbiddenCharactersTrailingSeparatorAndWhitespace, expected, name, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/UnusedCommandQueryEventTagAnalyzerTests.cs` | cultureName, expectedTitle, Title_IsLocalizedWithEnglishFallback |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/UnusedCommandQueryEventTagCodeFixTests.cs` | cultureName, expectedTitle, cultureName, ReplaceTitle_IsLocalizedWithEnglishFallback, expectedTitle, ... |
| `src/Filin/tests/TestDomain.cs` | ProjectionId, ProjectorId, InMemoryOnly |
| `src/Filin/tests/TestSupport.cs` | _loadCalls, LoadCalls |

## Connected Communities

- **Filin.Abstractions/gen · EventTypeNameValidation** (11 cross-edges)
- **tests/Filin.Abstractions.Tests +8 dirs** (7 cross-edges)
- **Filin.Abstractions · GetDiagnosticsAsync · ProjectorIdCodeFixProvider** (3 cross-edges)
- **tests/Filin.Generators.Tests +14 dirs** (2 cross-edges)
- **Filin.Abstractions · InvalidTagNameCodeFixProvider** (2 cross-edges)
- **Release.Automation** (2 cross-edges)
- **Filin.Abstractions · FindSimilar** (1 cross-edges)
- **tests/Integration +8 dirs** (1 cross-edges)
- **Filin.Abstractions · GetString** (1 cross-edges)
- **gen/Filin.CodeFixes · ProjectorIdCodeFixProvider** (1 cross-edges)
- **Filin.Abstractions · AnalyzeType** (1 cross-edges)
- **Release.Automation/src +2 dirs** (1 cross-edges)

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
analyze(operation:"communities", id:"community-244")
explore(operation:"context", task:"understand tests/Filin.Generators.Tests +4 dirs", format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
