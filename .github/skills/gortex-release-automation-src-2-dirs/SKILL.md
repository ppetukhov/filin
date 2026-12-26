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
| `eng/Release.Automation/src/AnalyzerReleasesManager.cs` | Name, NewRulesSection, newline, fileName, ParseSections, ... |
| `eng/Release.Automation/src/ChangelogManager.cs` | TryCreateEntry, channel, lines, WriteReleaseNotes, Changed, ... |
| `eng/Release.Automation/src/Configuration.cs` | Release, Debug, Configuration |
| `eng/Release.Automation/src/DependencyGraphBuilder.cs` | BuildDependencyLevels, contexts, DependencyGraphBuilder |
| `eng/Release.Automation/src/DependencyReleaseEvaluator.cs` | contexts, versionsPropsFile, ctx, versionsPropsFile, rootDirectory, ... |
| `eng/Release.Automation/src/GitCommit.cs` | Hash, GitCommit, Body, Subject |
| `eng/Release.Automation/src/GitTasksHelper.cs` | relativePath, HasBreakingCommitMarker, tagName, GetLatestStableTag, rootDirectory, ... |
| `eng/Release.Automation/src/ProjectReleaseContext.cs` | Dependencies, BumpType, CurrentVersion, IsNewProject, ReleativePath, ... |
| `eng/Release.Automation/src/PublicApiManager.cs` | DetermineHybridBumpType, NullableEnableHeader, baselineTag, UnshippedApiFileName, project, ... |
| `eng/Release.Automation/src/ReleaseBuild.cs` | Main, Logger, ForceProjects, BumpVersions, ArtifactsDirectory, ... |
| `eng/Release.Automation/src/ReleaseChannel.cs` | Alpha, Beta, ReleaseChannel, Rc, Stable |
| `eng/Release.Automation/src/VersionBumpProcessor.cs` | allSolutionProjects, EvaluateDirectChanges, logger, contexts, diffText, ... |
| `eng/Release.Automation/src/VersionBumpType.cs` | None, Major, VersionBumpType, Patch, Minor |
| `eng/Release.Automation/src/VersionCalculator.cs` | promoteToMajor, promoteToMajor, currentVersionString, bumpType, rootDirectory, ... |
| `eng/Release.Automation/tests/AnalyzerReleasesManagerTests.cs` | DetermineHybridBumpType_ShouldReturnMinor_WhenShippedHasAddedRulesInGitDiff, PromoteUnshippedToShipped_ShouldDoNothing_WhenUnshippedContainsOnlyCommentsAndEmptyTables, CreateAnalyzerPackageSolutionAsync, DetermineHybridBumpType_ShouldReturnMinor_WhenUnshippedContainsChangedRules, DetermineHybridBumpType_ShouldReturnNone_WhenUnshippedContainsOnlyCommentsAndEmptyTables, ... |
| `eng/Release.Automation/tests/ChangelogManagerTests.cs` | ReleaseDate, relativeDirectory, WriteReleaseNotes_ShouldNotWriteNotesForAlpha, Update_ShouldRecognizeBreakingChangeFooter, CreateProjectAsync, ... |
| `eng/Release.Automation/tests/DependencyGraphBuilderTests.cs` | BuildDependencyLevels_ShouldGroupDiamondGraph_Correctly, BuildDependencyLevels_ShouldOrderLinearDependencyChain_IntoSequentialLevels, BuildDependencyLevels_ShouldThrowInvalidOperationException_WhenCircularDependencyExists, BuildDependencyLevels_ShouldGroupIndependentProjects_IntoFirstLevel, DependencyGraphBuilderTests |
| `eng/Release.Automation/tests/DependencyReleaseEvaluatorTests.cs` | HaveAnyDependenciesUpdatedSinceBaseline_ShouldReturnTrue_WhenBaselineTagIsNull, HaveAnyDependenciesUpdatedSinceBaseline_ShouldReturnFalse_WhenDependencyMissingFromContextsDictionary, expectedResult, bumpType, HaveAnyDependenciesUpdatedSinceBaseline_ShouldReturnTrue_WhenDependencyIsMissingFromHistoricalVersionsProps, ... |
| `eng/Release.Automation/tests/GitTasksHelperTests.cs` | HasFeatureCommitMarker_ShouldIsolateByProjectDirectory, HasSecurityFixMarker_ShouldMatchVariousSecurityKeywordsAndIdentifiers, expectedResult, GitDiff_ShouldReturnDiffLines_WhenFileWasModifiedSinceBaselineTag, commitMessage, ... |
| `eng/Release.Automation/tests/ProjectReleaseContextBuilder.cs` | ForProject, WithDependencies, channel, bumpType, WithCurrentVersion, ... |
| `eng/Release.Automation/tests/ProjectReleaseContextTests.cs` | ProjectReleaseContextTests, CalculatedVersion_ShouldNotResetCache_WhenMutatedWithSameValue, CalculatedVersion_ShouldResetCache_WhenBumpTypeOrHasSecurityFixChanges |
| `eng/Release.Automation/tests/PublicApiManagerTests.cs` | PromoteUnshippedApiToShipped_ShouldRemoveSignatures_WhenUnshippedContainsRemovedMarker, PromoteUnshippedApiToShipped_ShouldMergeUnshippedIntoShipped_AndResetUnshippedFile, DetermineHybridBumpType_ShouldReturnMajor_WhenUnshippedContainsRemovedMarker, PromoteUnshippedApiToShipped_ShouldSortEntriesAlphabetically_WithHeaderAtTop, PromoteUnshippedApiToShipped_ShouldDoNothing_WhenUnshippedContainsOnlyHeaderAndComments, ... |
| `eng/Release.Automation/tests/TestWorkspace.cs` | CreateWorkspace, Dispose, relativePath, InitGitRepositoryAsync, CommitAllAsync, ... |
| `eng/Release.Automation/tests/VersionBumpProcessorTests.cs` | Execute_ShouldIgnoreProjects_WithoutPackableProperties, Execute_ShouldPromoteAnalyzerReleases_OnlyWhenChannelIsStable, Execute_ShouldDetectNewProject_AndInitializeVersionInVersionsProps, Execute_ShouldIgnoreDirectoryPackagesPropsChanges_WhenUpdatedPackageIsNotReferencedByProject, Execute_ShouldTriggerCascadePatch_WhenDependencyHasMajorBump, ... |
| `eng/Release.Automation/tests/VersionCalculatorTests.cs` | bumpType, expectedVersion, currentVersion, CalculateNextVersion_ShouldThrowArgumentOutOfRangeException_WhenBumpTypeIsNoneOnExistingProject, channel, ... |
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
- **tests/Filin.Abstractions.Tests +7 dirs** (5 cross-edges)

## How to Explore

```
analyze(operation:"communities", id:"community-5")
explore(operation:"context", task:"understand Release.Automation/src +2 dirs", format:"gcx")
relations(operation:"usages", target:{symbol:"eng/Release.Automation/tests/ChangelogManagerTests.cs::ChangelogManagerTests.Update_ShouldCreateChangelogWithSectionsForMultiplePackages"}, format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
