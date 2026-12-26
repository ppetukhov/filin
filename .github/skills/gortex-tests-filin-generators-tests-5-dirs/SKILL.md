---
name: gortex-tests-filin-generators-tests-5-dirs
description: "Work in the tests/Filin.Generators.Tests +5 dirs area — 517 symbols across 38 files (81% cohesion)"
---

# tests/Filin.Generators.Tests +5 dirs

517 symbols | 38 files | 81% cohesion

## When to Use

Use this skill when working on files in:
- `eng/Release.Automation/tests/ChangelogManagerTests.cs`
- `eng/Release.Automation/tests/ReleaseChannelExtensionsTests.cs`
- `eng/Release.Automation/tests/VersionBumpProcessorTests.cs`
- `eng/Release.Automation/tests/VersionsPropsDocumentTests.cs`
- `playground/Playground.Web.Tests/DynamicProductPriceIntegrationTests.cs`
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
| `eng/Release.Automation/tests/ReleaseChannelExtensionsTests.cs` | expectedResult, IsExplicitRelease_ShouldReturnExpectedResult_ForGivenReleaseChannel, channel, ReleaseChannelExtensionsTests |
| `eng/Release.Automation/tests/VersionBumpProcessorTests.cs` | expectedPackage, GetChangedPackageNames_ShouldExtractPackageNamesFromDiffText, diffLine |
| `eng/Release.Automation/tests/VersionsPropsDocumentTests.cs` | projectName, version, expectedTagName, projectName, GetVersionXmlTagName_ShouldFormatProjectNameToXmlTag, ... |
| `playground/Playground.Web.Tests/DynamicProductPriceIntegrationTests.cs` | invalidQuantity, PlaceOrder_ShouldReturn422UnprocessableEntity_WhenQuantityIsInvalid |
| `src/Filin.Abstractions/src/EventPosition.cs` | other, CompareTo |
| `src/Filin.Abstractions/src/EventType.cs` | formatProvider, ToString, format |
| `src/Filin.Abstractions/src/IdSpan.cs` | id, format, Equals, destination, format, ... |
| `src/Filin.Abstractions/src/ProjectionId.cs` | CompareTo, bytesWritten, obj, TryFormat, ProjectorId, ... |
| `src/Filin.Abstractions/src/ProjectorId.cs` | ToString, obj, Equals, other, rawIdSpan, ... |
| `src/Filin.Abstractions/src/Tag.cs` | formatProvider, format, ToString, ToString, other, ... |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/EventPositionTests.cs` | EventPosition_Constructor_From_Zero, EventPosition_Constructor_From_LongValue, valueY, valueY, format, ... |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/EventTypeTests.cs` | expectedValue, formatProvider, EventType_ISpanFormattable_TryFormat_Return_True_With_FormatProvider, expectedString, expectedString, ... |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/EventTypesTests.cs` | index, Indexer_InvalidIndexOnEmptyCollection_ShouldThrowArgumentOutOfRangeException |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/IdSpanTests.cs` | IdSpan_IUtf8SpanFormattable_TryFormat, format, id, IdSpan_IUtf8SpanFormattable_TryFormat_Return_False_When_Small_Destination_Size, IdSpan_Constructor_From_ByteArray, ... |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/ProjectionIdTests.cs` | ProjectionId_ISpanFormattable_TryFormat_Return_True_When_IsDefault, keyY, ProjectionId_ISpanFormattable_TryFormat_Return_True_With_Format_Return_True, projectorId, formatProvider, ... |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/ProjectorIdTests.cs` | format, format, formatProvider, ProjectorId_Constructor_From_Null_Or_EmptyString_With_Version_0, ProjectorId_FromIdentity, ... |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/StableHashTests.cs` | StableHash_ComputeHash_From_Bytes, HASH64_OF_EMPTY, TextWithExpectedHash, expectedHash, value, ... |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/TagTests.cs` | nameY, Tag_ISpanFormattable_TryFormat_Return_True_When_IsDefault, expectedHash, name, Tag_CompareTo, ... |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/TagsTests.cs` | index, index, Indexer_InvalidIndexOnEmptyCollection_ShouldThrowArgumentOutOfRangeException, Indexer_IndexOutOfBounds_ShouldThrowArgumentOutOfRangeException |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/CatalogEdgeTests.cs` | name, expected, HasVersionSuffix_HandlesShortAndNullNames |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/CommandQueryEventTagAnalysisTests.cs` | IsTagUsed_MatchesDynamicAndFixedTags, expected, isDynamic, tag, sourceTag |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTypeCatalogTests.cs` | GetBaseName_ParsesOnlyValidUnsignedVersionSuffix, eventType, expected |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTypeNameValidationEdgeTests.cs` | expected, EventTypeNameValidationEdgeTests, name, HasVersionSuffix_HandlesShortAndNullNames |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTypeNameValidationTests.cs` | versionSpecified, expected, expected, name, expectedVersion, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/InvalidEventTypeNameCodeFixTests.cs` | expectedReplaceTitle, cultureName, expectedMoveTitle, expectedRemoveTitle, FixTitles_AreLocalizedWithEnglishFallback |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/MissingPartialModifierCodeFixTests.cs` | FixTitle_IsLocalizedWithEnglishFallback, cultureName, expectedTitle |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/MissingProjectorQueryEventTypesCodeFixTests.cs` | expectedTitle, cultureName, FixTitle_IsLocalizedWithEnglishFallback |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/ProjectorIdCodeFixGuardTests.cs` | GetProjectorName_TrimsProjectorAndStateSuffixes, expectedName, typeName |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/ProjectorIdCodeFixTests.cs` | ImplementFix_DoesNotOfferAction_ForInvalidProjectMethod, projectMethod |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/ProjectorNameValidationTests.cs` | IsValidProjectorName_ValidatesCharactersAndWhitespace, expected, versionSpecified, expected, name, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryEventTypesCodeFixTests.cs` | FixTitles_AreLocalizedWithEnglishFallback, expectedRemoveTitle, cultureName, expectedReplaceTitle |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryTagCodeFixTests.cs` | cultureName, cultureName, expectedTitle, FixTitle_IsLocalizedWithEnglishFallback, expectedTitle, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/TagNameValidationTests.cs` | SanitizeTagName_RemovesForbiddenCharactersTrailingSeparatorAndWhitespace, name, TagNameValidationTests, name, IsValidTagName_ValidatesCharactersWhitespaceAndTrailingSeparator, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/UnusedCommandQueryEventTagAnalyzerTests.cs` | Title_IsLocalizedWithEnglishFallback, expectedTitle, cultureName |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/UnusedCommandQueryEventTagCodeFixTests.cs` | RemoveTitle_IsLocalizedWithEnglishFallback, cultureName, expectedTitle, ReplaceTitle_IsLocalizedWithEnglishFallback, cultureName, ... |
| `src/Filin/tests/TestDomain.cs` | ProjectorId, ProjectionId, InMemoryOnly |
| `src/Filin/tests/TestSupport.cs` | LoadCalls, _loadCalls |

## Connected Communities

- **Filin.Abstractions/gen · EventTypeNameValidation** (11 cross-edges)
- **tests/Filin.Abstractions.Tests +8 dirs** (7 cross-edges)
- **Filin.Abstractions · GetDiagnosticsAsync · ProjectorIdCodeFixProvider** (3 cross-edges)
- **Filin.Abstractions · InvalidTagNameCodeFixProvider** (2 cross-edges)
- **Release.Automation** (2 cross-edges)
- **tests/Filin.Generators.Tests +14 dirs** (2 cross-edges)
- **Release.Automation/src +2 dirs** (1 cross-edges)
- **Filin.Abstractions · FindSimilar** (1 cross-edges)
- **Filin.Abstractions · GetString** (1 cross-edges)
- **gen/Filin.CodeFixes · ProjectorIdCodeFixProvider** (1 cross-edges)
- **tests/Integration +8 dirs** (1 cross-edges)
- **Filin.Abstractions · AnalyzeType** (1 cross-edges)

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

## How to Explore

```
analyze(operation:"communities", id:"community-240")
explore(operation:"context", task:"understand tests/Filin.Generators.Tests +5 dirs", format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
