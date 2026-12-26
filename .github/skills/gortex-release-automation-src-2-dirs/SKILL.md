---
name: gortex-release-automation-src-2-dirs
description: "Work in the Release.Automation/src +2 dirs area — 464 symbols across 27 files (96% cohesion)"
---

# Release.Automation/src +2 dirs

464 symbols | 27 files | 96% cohesion

## When to Use

Use this skill when working on files in:
- `benchmarks/Filin.Benchmarks/Domain.cs`
- `eng/Release.Automation/src/AnalyzerReleasesManager.cs`
- `eng/Release.Automation/src/ChangelogManager.cs`
- `eng/Release.Automation/src/Configuration.cs`
- `eng/Release.Automation/src/DependencyGraphBuilder.cs`
- `eng/Release.Automation/src/DependencyReleaseEvaluator.cs`
- `eng/Release.Automation/src/GitCommit.cs`
- `eng/Release.Automation/src/GitTasksHelper.cs`
- `eng/Release.Automation/src/ProjectReleaseContext.cs`
- `eng/Release.Automation/src/PublicApiManager.cs`
- `eng/Release.Automation/src/ReleaseBuild.cs`
- `eng/Release.Automation/src/ReleaseChannel.cs`
- `eng/Release.Automation/src/VersionBumpProcessor.cs`
- `eng/Release.Automation/src/VersionBumpType.cs`
- `eng/Release.Automation/src/VersionCalculator.cs`
- `eng/Release.Automation/tests/AnalyzerReleasesManagerTests.cs`
- `eng/Release.Automation/tests/ChangelogManagerTests.cs`
- `eng/Release.Automation/tests/DependencyGraphBuilderTests.cs`
- `eng/Release.Automation/tests/DependencyReleaseEvaluatorTests.cs`
- `eng/Release.Automation/tests/GitTasksHelperTests.cs`
- `eng/Release.Automation/tests/ProjectReleaseContextBuilder.cs`
- `eng/Release.Automation/tests/ProjectReleaseContextTests.cs`
- `eng/Release.Automation/tests/PublicApiManagerTests.cs`
- `eng/Release.Automation/tests/TestWorkspace.cs`
- `eng/Release.Automation/tests/VersionBumpProcessorTests.cs`
- `eng/Release.Automation/tests/VersionCalculatorTests.cs`
- `eng/Release.Automation/tests/VersionsPropsDocumentTests.cs`

## Key Files

| File | Symbols |
|------|---------|
| `benchmarks/Filin.Benchmarks/Domain.cs` | domainEvent, Project |
| `eng/Release.Automation/src/AnalyzerReleasesManager.cs` | ExtractHeaderLines, HasEntries, logger, newline, GetReleaseFiles, ... |
| `eng/Release.Automation/src/ChangelogManager.cs` | Update, type, releasedProjects, FindInsertionIndex, ResolveBaselineTag, ... |
| `eng/Release.Automation/src/Configuration.cs` | Configuration, Release, Debug |
| `eng/Release.Automation/src/DependencyGraphBuilder.cs` | BuildDependencyLevels, contexts, DependencyGraphBuilder |
| `eng/Release.Automation/src/DependencyReleaseEvaluator.cs` | versionsPropsFile, HaveAnyDependenciesUpdatedSinceBaseline, ctx, LoadVersionsDocAtTag, versionsPropsFile, ... |
| `eng/Release.Automation/src/GitCommit.cs` | GitCommit, Hash, Subject, Body |
| `eng/Release.Automation/src/GitTasksHelper.cs` | HasFeatureCommitMarker, tagName, FeatureCommitRegex, rootDirectory, baselineTag, ... |
| `eng/Release.Automation/src/ProjectReleaseContext.cs` | HasSecurityFix, Channel, CurrentVersion, RootDirectory, CalculatedVersion, ... |
| `eng/Release.Automation/src/PublicApiManager.cs` | UnshippedApiFileName, logger, NullableEnableHeader, rootDirectory, PublicApiManager, ... |
| `eng/Release.Automation/src/ReleaseBuild.cs` | ChangelogFile, Compile, Logger, BumpVersions, ReleaseTags, ... |
| `eng/Release.Automation/src/ReleaseChannel.cs` | Alpha, Beta, Stable, ReleaseChannel, Rc |
| `eng/Release.Automation/src/VersionBumpProcessor.cs` | VersionBumpProcessor, logger, ApplyFinalVersionBumps, PackageVersionDiffRegex, contexts, ... |
| `eng/Release.Automation/src/VersionBumpType.cs` | Patch, Minor, VersionBumpType, None, Major |
| `eng/Release.Automation/src/VersionCalculator.cs` | patch, currentVersionString, VersionCalculator, promoteToMajor, promoteToMajor, ... |
| `eng/Release.Automation/tests/AnalyzerReleasesManagerTests.cs` | PromoteUnshippedToShipped_ShouldPromoteFilesInReferencedGeneratorProject, PromoteUnshippedToShipped_ShouldDoNothing_WhenUnshippedFileDoesNotExist, DetermineHybridBumpType_ShouldReturnNone_WhenNoAnalyzerReleaseFilesExist, PromoteUnshippedToShipped_ShouldAppendReleaseSection_AndResetUnshippedFile, DetermineHybridBumpType_ShouldReturnNone_WhenUnshippedContainsOnlyCommentsAndEmptyTables, ... |
| `eng/Release.Automation/tests/ChangelogManagerTests.cs` | relativeDirectory, CreateProjectAsync, ReleaseDate, Update_ShouldBeIdempotent_WhenCalledTwiceForSameVersion, ws, ... |
| `eng/Release.Automation/tests/DependencyGraphBuilderTests.cs` | BuildDependencyLevels_ShouldThrowInvalidOperationException_WhenCircularDependencyExists, DependencyGraphBuilderTests, BuildDependencyLevels_ShouldGroupDiamondGraph_Correctly, BuildDependencyLevels_ShouldOrderLinearDependencyChain_IntoSequentialLevels, BuildDependencyLevels_ShouldGroupIndependentProjects_IntoFirstLevel |
| `eng/Release.Automation/tests/DependencyReleaseEvaluatorTests.cs` | HaveAnyDependenciesUpdatedSinceBaseline_ShouldReturnFalse_WhenDependencyMissingFromContextsDictionary, DependencyReleaseEvaluatorTests, HaveAnyDependenciesUpdatedSinceBaseline_ShouldReturnFalse_WhenHistoricalVersionMatchesEffectiveVersion, HaveAnyDependenciesUpdatedSinceBaseline_ShouldReturnTrue_WhenBaselineTagIsNull, channel, ... |
| `eng/Release.Automation/tests/GitTasksHelperTests.cs` | HasFeatureCommitMarker_ShouldIsolateByProjectDirectory, expectedResult, HasBreakingCommitMarker_ShouldIsolateByProjectDirectory, HasCommitsSince_ShouldEvaluateAgainstHEAD_WhenBaselineTagIsNull, commitMessage, ... |
| `eng/Release.Automation/tests/ProjectReleaseContextBuilder.cs` | relativePath, WithRelativePath, ForProject, promote, WithBumpType, ... |
| `eng/Release.Automation/tests/ProjectReleaseContextTests.cs` | CalculatedVersion_ShouldResetCache_WhenBumpTypeOrHasSecurityFixChanges, ProjectReleaseContextTests, CalculatedVersion_ShouldNotResetCache_WhenMutatedWithSameValue |
| `eng/Release.Automation/tests/PublicApiManagerTests.cs` | DetermineHybridBumpType_ShouldIgnoreCommentsAndNullableHeaderInUnshipped, DetermineHybridBumpType_ShouldReturnMinor_WhenUnshippedContainsNewSignatures, PublicApiManagerTests, PromoteUnshippedApiToShipped_ShouldDoNothing_WhenUnshippedFileDoesNotExist, PromoteUnshippedApiToShipped_ShouldSortEntriesAlphabetically_WithHeaderAtTop, ... |
| `eng/Release.Automation/tests/TestWorkspace.cs` | CreateTagAsync, CreateFileCommitWithTagsAsync, TestWorkspace.<init>, CreateTextFileAsync, CreateSolutionAsync, ... |
| `eng/Release.Automation/tests/VersionBumpProcessorTests.cs` | Execute_ShouldInitializeNewProjectAs100_WhenPromoteToMajorIsTrueAndChannelIsExplicit, Logger, Execute_ShouldIgnoreProjects_WithoutPackableProperties, Execute_ShouldIgnoreDirectoryPackagesPropsChanges_WhenUpdatedPackageIsNotReferencedByProject, Execute_ShouldTriggerCascadePatch_WhenDependencyHasBreakingChangeFooter, ... |
| `eng/Release.Automation/tests/VersionCalculatorTests.cs` | expectedVersion, isNewProject, CalculateNextVersion_ShouldThrowArgumentOutOfRangeException_WhenBumpTypeIsNoneOnExistingProject, bumpType, currentVersion, ... |
| `eng/Release.Automation/tests/VersionsPropsDocumentTests.cs` | LoadOrCreate_ShouldLoadExistingFile_WhenFileExistsOnDisk |

## Entry Points

- `eng/Release.Automation/tests/ChangelogManagerTests.cs::ChangelogManagerTests.Update_ShouldCreateChangelogWithSectionsForMultiplePackages`
- `eng/Release.Automation/tests/ChangelogManagerTests.cs::ChangelogManagerTests.Update_ShouldGenerateGroupedSectionFromCommits_AndPreserveExistingSections`
- `eng/Release.Automation/tests/DependencyGraphBuilderTests.cs::DependencyGraphBuilderTests.BuildDependencyLevels_ShouldGroupDiamondGraph_Correctly`
- `eng/Release.Automation/tests/AnalyzerReleasesManagerTests.cs::AnalyzerReleasesManagerTests.PromoteUnshippedToShipped_ShouldAppendReleaseSection_AndResetUnshippedFile`
- `eng/Release.Automation/tests/DependencyReleaseEvaluatorTests.cs::DependencyReleaseEvaluatorTests.HaveAnyDependenciesUpdatedSinceBaseline_ShouldReturnTrue_WhenOneOfMultipleDependenciesIsUpdated`

## Connected Communities

- **Release.Automation/src** (13 cross-edges)
- **Release.Automation** (11 cross-edges)
- **tests/Filin.Abstractions.Tests +8 dirs** (5 cross-edges)

## How to Explore

```
analyze(operation:"communities", id:"community-5")
explore(operation:"context", task:"understand Release.Automation/src +2 dirs", format:"gcx")
relations(operation:"usages", target:{symbol:"eng/Release.Automation/tests/ChangelogManagerTests.cs::ChangelogManagerTests.Update_ShouldCreateChangelogWithSectionsForMultiplePackages"}, format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
