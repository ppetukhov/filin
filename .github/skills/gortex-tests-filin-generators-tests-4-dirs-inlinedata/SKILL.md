---
name: gortex-tests-filin-generators-tests-4-dirs-inlinedata
description: "Work in the tests/Filin.Generators.Tests +4 dirs · InlineData area — 526 symbols across 37 files (81% cohesion)"
---

# tests/Filin.Generators.Tests +4 dirs · InlineData

526 symbols | 37 files | 81% cohesion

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
| `eng/Release.Automation/tests/ReleaseChannelExtensionsTests.cs` | IsExplicitRelease_ShouldReturnExpectedResult_ForGivenReleaseChannel, channel, expectedResult, ReleaseChannelExtensionsTests |
| `eng/Release.Automation/tests/VersionBumpProcessorTests.cs` | GetChangedPackageNames_ShouldExtractPackageNamesFromDiffText, expectedPackage, diffLine |
| `eng/Release.Automation/tests/VersionsPropsDocumentTests.cs` | version, projectName, TrySetVersion_ShouldThrowArgumentException_WhenInputsAreNullOrWhitespace, expectedTagName, projectName, ... |
| `src/Filin.Abstractions/src/EventPosition.cs` | CompareTo, other |
| `src/Filin.Abstractions/src/EventType.cs` | formatProvider, TryFormat, provider, format, AsSpan, ... |
| `src/Filin.Abstractions/src/IdSpan.cs` | TryFormat, IdSpan.<init>, obj, GetHashCode, provider, ... |
| `src/Filin.Abstractions/src/ProjectionId.cs` | formatProvider, ToString, key, Deconstruct, ToString, ... |
| `src/Filin.Abstractions/src/ProjectorId.cs` | ProjectorId.<init>, formatProvider, ToString, utf8Destination, id, ... |
| `src/Filin.Abstractions/src/Tag.cs` | format, other, CompareTo, ToString, ToString, ... |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/EventPositionTests.cs` | value, valueY, EventPosition_IUtf8SpanFormattable_TryFormat_Return_True_With_FormatProvider, format, expectedString, ... |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/EventTypeTests.cs` | formatProvider, MemberData, EventType_IUtf8SpanFormattable_TryFormat_Return_True_With_FormatProvider, formatProvider, nameY, ... |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/EventTypesTests.cs` | index, Indexer_InvalidIndexOnEmptyCollection_ShouldThrowArgumentOutOfRangeException |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/IdSpanTests.cs` | _, expectedHash, valueX, expectedHash, IdSpan_IUtf8SpanFormattable_TryFormat, ... |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/ProjectionIdTests.cs` | expectedString, keyX, format, expectedValue, ProjectionId_CompareTo, ... |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/ProjectorIdTests.cs` | version, formatProvider, ProjectorId_IUtf8SpanFormattable_TryFormat_Return_True_With_FormatProvider, format, ProjectorId_Equals_Return_True_With_Version, ... |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/StableHashTests.cs` | StableHashTests, TextWithExpectedHash, expectedHash, value, HASH64_OF_EMPTY, ... |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/TagTests.cs` | Tag_Equals_Return_False, expectedString, Tag_Constructor_From_Null_Or_EmptyString, Tag_IUtf8SpanFormattable_TryFormat_Return_True_With_FormatProvider, nameX, ... |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/TagsTests.cs` | index, Indexer_IndexOutOfBounds_ShouldThrowArgumentOutOfRangeException, Indexer_InvalidIndexOnEmptyCollection_ShouldThrowArgumentOutOfRangeException, index |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/CatalogEdgeTests.cs` | expected, HasVersionSuffix_HandlesShortAndNullNames, name |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/CommandQueryEventTagAnalysisTests.cs` | IsTagUsed_MatchesDynamicAndFixedTags, sourceTag, tag, expected, isDynamic |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTypeCatalogTests.cs` | GetBaseName_ParsesOnlyValidUnsignedVersionSuffix, eventType, expected |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTypeNameValidationEdgeTests.cs` | name, expected, HasVersionSuffix_HandlesShortAndNullNames, EventTypeNameValidationEdgeTests |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTypeNameValidationTests.cs` | name, name, expected, versionSpecified, IsValidName_ValidatesCharactersAndWhitespace, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/InvalidEventTypeNameCodeFixTests.cs` | expectedRemoveTitle, expectedMoveTitle, expectedReplaceTitle, FixTitles_AreLocalizedWithEnglishFallback, cultureName |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/MissingPartialModifierCodeFixTests.cs` | FixTitle_IsLocalizedWithEnglishFallback, expectedTitle, cultureName |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/MissingProjectorQueryEventTypesCodeFixTests.cs` | expectedTitle, FixTitle_IsLocalizedWithEnglishFallback, cultureName |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/ProjectorIdCodeFixGuardTests.cs` | expectedName, GetProjectorName_TrimsProjectorAndStateSuffixes, typeName |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/ProjectorIdCodeFixTests.cs` | projectMethod, ImplementFix_DoesNotOfferAction_ForInvalidProjectMethod |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/ProjectorNameValidationTests.cs` | versionSpecified, IsValidProjectorName_ValidatesVersionSuffixOnlyWhenVersionIsOmitted, name, IsValidProjectorName_ValidatesCharactersAndWhitespace, ProjectorNameValidationTests, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryEventTypesCodeFixTests.cs` | FixTitles_AreLocalizedWithEnglishFallback, cultureName, expectedRemoveTitle, expectedReplaceTitle |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryTagCodeFixTests.cs` | cultureName, FixTitle_IsLocalizedWithEnglishFallback, expectedTitle, FixTitle_IsLocalizedWithEnglishFallback, expectedTitle, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/TagNameValidationTests.cs` | SanitizeTagName_RemovesForbiddenCharactersTrailingSeparatorAndWhitespace, expected, IsValidTagName_ValidatesCharactersWhitespaceAndTrailingSeparator, TagNameValidationTests, name, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/UnusedCommandQueryEventTagAnalyzerTests.cs` | cultureName, Title_IsLocalizedWithEnglishFallback, expectedTitle |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/UnusedCommandQueryEventTagCodeFixTests.cs` | expectedTitle, ReplaceTitle_IsLocalizedWithEnglishFallback, cultureName, expectedTitle, cultureName, ... |
| `src/Filin/tests/TestDomain.cs` | ProjectionId, ProjectorId, InMemoryOnly |
| `src/Filin/tests/TestSupport.cs` | LoadCalls, _loadCalls |

## Connected Communities

- **Filin.Abstractions/gen · EventTypeNameValidation** (11 cross-edges)
- **tests/Filin.Abstractions.Tests +7 dirs** (9 cross-edges)
- **Filin.Abstractions · GetDiagnosticsAsync · ProjectorIdCodeFixProvider** (3 cross-edges)
- **Filin.Abstractions · InvalidTagNameCodeFixProvider** (2 cross-edges)
- **tests/Filin.Generators.Tests +14 dirs** (2 cross-edges)
- **Release.Automation** (2 cross-edges)
- **tests/Integration +8 dirs** (1 cross-edges)
- **Filin.Abstractions · AnalyzeType** (1 cross-edges)
- **Release.Automation/src +2 dirs** (1 cross-edges)
- **Filin.Abstractions · FindSimilar** (1 cross-edges)
- **Filin.Abstractions · GetString** (1 cross-edges)
- **gen/Filin.CodeFixes · ProjectorIdCodeFixProvider** (1 cross-edges)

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
analyze(operation:"communities", id:"community-241")
explore(operation:"context", task:"understand tests/Filin.Generators.Tests +4 dirs · InlineData", format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
