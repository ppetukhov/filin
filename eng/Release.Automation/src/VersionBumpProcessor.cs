using System.Collections.Immutable;

using Microsoft.Build.Construction;
using Microsoft.Extensions.Logging;

using Nuke.Common.IO;
using Nuke.Common.ProjectModel;

namespace Release.Automation;

/// <summary>
/// Encapsulates the multi-pass version bumping pipeline for solution projects.
/// </summary>
static class VersionBumpProcessor
{
    const string IsPackableProperty = "IsPackable";
    const string GeneratePackageOnBuildProperty = "GeneratePackageOnBuild";
    const string TrueValue = "true";
    const string DirectoryPackagesPropsFileName = "Directory.Packages.props";

    /// <summary>
    /// Executes the full version bump evaluation pipeline (Passes 1–4) and updates central versions.
    /// </summary>
    public static ImmutableList<ProjectReleaseContext> Execute(
        ImmutableList<Project> allSolutionProjects,
        AbsolutePath rootDirectory,
        RelativePath versionsPropsFile,
        ReleaseChannel channel,
        bool promoteToMajor,
        IReadOnlyCollection<string> forceProjects,
        ILogger logger) =>
        ExecuteWithResult(
            allSolutionProjects,
            rootDirectory,
            versionsPropsFile,
            channel,
            promoteToMajor,
            forceProjects,
            logger).ProjectsToPack;

    /// <summary>
    /// Executes the full version bump evaluation pipeline and returns both projects to pack and every packable project.
    /// </summary>
    public static VersionBumpResult ExecuteWithResult(
        ImmutableList<Project> allSolutionProjects,
        AbsolutePath rootDirectory,
        RelativePath versionsPropsFile,
        ReleaseChannel channel,
        bool promoteToMajor,
        IReadOnlyCollection<string> forceProjects,
        ILogger logger)
    {
        var versionsPropsPath = rootDirectory / versionsPropsFile;

        var versionsPropsDocument = VersionsPropsDocument.LoadOrCreate(versionsPropsPath, logger);

        // Pass 1: Evaluate direct commits, CPM updates, and PublicAPI status
        var contexts = EvaluateDirectChanges(rootDirectory, allSolutionProjects, versionsPropsDocument, channel, promoteToMajor, logger);

        // Pass 2: Cascade bumps for Major changes or Security fixes in dependencies
        EvaluateCascadeBumps(contexts, logger);

        // Pass 3: Evaluate --force-projects flag
        EvaluateForceProjects(contexts, versionsPropsFile, forceProjects, logger);

        // Pass 4: Calculate final versions, update XML nodes, and promote PublicAPI
        var activeProjects = ApplyFinalVersionBumps(contexts, versionsPropsDocument, channel, logger);

        // Save updated XML file if explicit release had changes
        if (channel.IsExplicitRelease && versionsPropsDocument.Changed)
        {
            versionsPropsDocument.Save(versionsPropsPath, logger);
        }

        var packableProjects = contexts.Values
            .OrderBy(ctx => ctx.Project.Name, StringComparer.Ordinal)
            .ToImmutableList();

        return new VersionBumpResult(activeProjects, packableProjects);
    }

    static ImmutableDictionary<Project, ProjectReleaseContext> EvaluateDirectChanges(
        AbsolutePath rootDirectory,
        ImmutableList<Project> allSolutionProjects,
        VersionsPropsDocument versionsPropsDocument,
        ReleaseChannel channel,
        bool promoteToMajor,
        ILogger logger)
    {
        var contexts = ImmutableDictionary<Project, ProjectReleaseContext>.Empty.ToBuilder();

        var allPackableProjects = allSolutionProjects
            .Where(p => string.Equals(p.GetProperty(IsPackableProperty), TrueValue, StringComparison.OrdinalIgnoreCase)
                     || string.Equals(p.GetProperty(GeneratePackageOnBuildProperty), TrueValue, StringComparison.OrdinalIgnoreCase));

        foreach (var project in allPackableProjects)
        {
            var dependencies = GetDirectProjectDependencies(project, allSolutionProjects);

            var isNewProject = false;

            if (!versionsPropsDocument.TryGetVersion(project.Name, out var version))
            {
                version = promoteToMajor && channel.IsExplicitRelease ? "1.0.0" : "0.1.0";
                isNewProject = true;
            }

            var tag = $"{project.Name}-v{version}";
            var baselineTag = GitTasksHelper.DoesGitTagExist(rootDirectory, tag) ? tag : null;

            var projectDirectory = (RelativePath)rootDirectory.GetRelativePathTo(project.Directory).ToString().Replace('\\', '/');

            var relatedPaths = AnalyzerReleasesManager.GetRelatedProjectDirectories(project)
                .Select(directory => rootDirectory.GetRelativePathTo(directory).ToString().Replace('\\', '/'))
                .Distinct(StringComparer.Ordinal)
                .Select(path => (RelativePath)path)
                .ToImmutableList();

            var hasDirectCommits = relatedPaths.Any(path => GitTasksHelper.HasCommitsSince(rootDirectory, path, baselineTag))
                                || HasCentralPackageChanges(rootDirectory, project, baselineTag, logger);

            var hasSecurityFix = hasDirectCommits
                              && relatedPaths.Any(path => GitTasksHelper.HasSecurityFixMarker(rootDirectory, path, baselineTag));

            var bumpType = VersionBumpType.None;

            if (hasDirectCommits)
            {
                if (relatedPaths.Any(path => GitTasksHelper.HasBreakingCommitMarker(rootDirectory, path, baselineTag)))
                {
                    logger.BehavioralBreakingChangeDetected(project.Name);
                    bumpType = VersionBumpType.Major;
                }
                else
                {
                    var publicApiBump = PublicApiManager.DetermineHybridBumpType(rootDirectory, project, baselineTag);
                    var analyzerBump = AnalyzerReleasesManager.DetermineHybridBumpType(rootDirectory, project, baselineTag);
                    var hybridBump = publicApiBump > analyzerBump ? publicApiBump : analyzerBump;

                    bumpType = hybridBump switch
                    {
                        VersionBumpType.Major => VersionBumpType.Major,
                        VersionBumpType.Minor => VersionBumpType.Minor,
                        VersionBumpType.Patch or VersionBumpType.None or
                        _ => relatedPaths.Any(path => GitTasksHelper.HasFeatureCommitMarker(rootDirectory, path, baselineTag))
                                ? VersionBumpType.Minor
                                : VersionBumpType.Patch,
                    };
                }
            }

            contexts[project] = new ProjectReleaseContext
            {
                RootDirectory = rootDirectory,
                Project = project,
                ReleativePath = projectDirectory,
                Dependencies = dependencies,
                IsNewProject = isNewProject,
                CurrentVersion = version,
                BaselineTag = baselineTag,
                BumpType = bumpType,
                Channel = channel,
                PromoteToMajor = promoteToMajor,
                HasSecurityFix = hasSecurityFix
            };
        }

        return contexts.ToImmutable();
    }

    static void EvaluateCascadeBumps(ImmutableDictionary<Project, ProjectReleaseContext> contexts, ILogger logger)
    {
        var levels = DependencyGraphBuilder.BuildDependencyLevels(contexts);

        // Skip Level 0 (base projects with no dependencies)
        foreach (var level in levels.Skip(1))
        {
            foreach (var ctx in level)
            {
                if (ctx.BumpType != VersionBumpType.None)
                {
                    continue;
                }

                // Check if any direct dependency was bumped or marked with a security fix
                var needsCascade = ctx.Dependencies.Any(dep =>
                    contexts.TryGetValue(dep, out var depCtx)
                    && (depCtx.BumpType == VersionBumpType.Major || depCtx.HasSecurityFix));

                if (needsCascade)
                {
                    ctx.BumpType = VersionBumpType.Patch;
                    ctx.HasSecurityFix = true;
                    logger.CascadeDependencyBump(ctx.Project.Name);
                }
            }
        }
    }

    static void EvaluateForceProjects(
        ImmutableDictionary<Project, ProjectReleaseContext> contexts,
        RelativePath versionsPropsFile,
        IReadOnlyCollection<string> forceProjects,
        ILogger logger)
    {
        if (forceProjects.Count == 0)
        {
            return;
        }

        var normalizedForceProjects = forceProjects
            .Where(static projectName => !string.IsNullOrWhiteSpace(projectName))
            .Select(static projectName => projectName.Trim())
            .ToImmutableHashSet(StringComparer.OrdinalIgnoreCase);

        if (normalizedForceProjects.IsEmpty)
        {
            return;
        }

        var matchedProjects = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var projectsToForce = new List<ProjectReleaseContext>();
        var rejectedProjects = new List<string>();

        foreach (var ctx in contexts.Values)
        {
            if (!normalizedForceProjects.Contains(ctx.Project.Name))
            {
                continue;
            }

            _ = matchedProjects.Add(ctx.Project.Name);

            if (ctx.BumpType != VersionBumpType.None)
            {
                continue;
            }

            if (DependencyReleaseEvaluator.HaveAnyDependenciesUpdatedSinceBaseline(versionsPropsFile, ctx, contexts))
            {
                projectsToForce.Add(ctx);
            }
            else
            {
                logger.IdleForcedReleaseSkipped(ctx.Project.Name);
                rejectedProjects.Add(ctx.Project.Name);
            }
        }

        rejectedProjects.AddRange(
            normalizedForceProjects
                .Where(projectName => !matchedProjects.Contains(projectName))
                .Order(StringComparer.Ordinal));

        if (rejectedProjects.Count > 0)
        {
            var projectNames = string.Join(", ", rejectedProjects.Order(StringComparer.Ordinal));
            throw new InvalidOperationException(
                $"Forced release was not applied to: {projectNames}. "
                + "Ensure each forced project is packable and has changed code or updated dependencies since its last release, or remove it from force_projects.");
        }

        foreach (var ctx in projectsToForce)
        {
            ctx.BumpType = VersionBumpType.Patch;
            logger.ForcedReleaseAccepted(ctx.Project.Name);
        }
    }

    static ImmutableList<ProjectReleaseContext> ApplyFinalVersionBumps(
        ImmutableDictionary<Project, ProjectReleaseContext> contexts,
        VersionsPropsDocument versionsPropsDocument,
        ReleaseChannel channel,
        ILogger logger)
    {
        var activeProjects = ImmutableList<ProjectReleaseContext>.Empty.ToBuilder();

        foreach (var ctx in contexts.Values)
        {
            if (ctx.BumpType == VersionBumpType.None)
            {
                logger.ProjectSkippedNoChanges(ctx.Project.Name);
                continue;
            }

            if (ctx.IsNewProject)
            {
                logger.NewProjectDetected(ctx.Project.Name, ctx.CurrentVersion);

                versionsPropsDocument[ctx.Project.Name] = ctx.CurrentVersion;
            }

            activeProjects.Add(ctx);

            if (ctx.Channel.IsExplicitRelease)
            {
                if (versionsPropsDocument.TrySetVersion(ctx.Project.Name, ctx.CalculatedVersion))
                {
#pragma warning disable CA1873 // Avoid potentially expensive logging
                    logger.ReleaseBump(ctx.Channel.ToString(), ctx.Project.Name, ctx.CurrentVersion, ctx.CalculatedVersion, ctx.BumpType.ToString());
#pragma warning restore CA1873 // Avoid potentially expensive logging
                }

                if (channel == ReleaseChannel.Stable)
                {
                    PublicApiManager.PromoteUnshippedApiToShipped(ctx.Project, logger);
                    AnalyzerReleasesManager.PromoteUnshippedToShipped(ctx.Project, ctx.CalculatedVersion, logger);
                }
            }
        }

        return activeProjects.ToImmutable();
    }

    /// <summary>
    /// Retrieves direct project dependencies (ProjectReference) contained within the solution.
    /// </summary>
    static ImmutableList<Project> GetDirectProjectDependencies(Project project, ImmutableList<Project> allSolutionProjects)
    {
        var root = ProjectRootElement.Open(project.Path);

        var projectReferences = root.Items
            .Where(item => string.Equals(item.ItemType, "ProjectReference", StringComparison.OrdinalIgnoreCase))
            .Select(item => item.Include)
            .Where(include => !string.IsNullOrEmpty(include));

        var result = ImmutableList<Project>.Empty.ToBuilder();

        foreach (var pref in projectReferences)
        {
            var prefPath = project.Directory / pref;

            foreach (var proj in allSolutionProjects)
            {
                if (prefPath == proj.Path)
                {
                    if (!result.Contains(proj))
                    {
                        result.Add(proj);
                    }
                    break;
                }
            }
        }

        return result.ToImmutable();
    }

    /// <summary>
    /// Checks if any packages referenced by the current project had their versions
    /// updated for a target framework used by the project since the specified baseline tag.
    /// </summary>
    static bool HasCentralPackageChanges(
        AbsolutePath rootDirectory,
        Project project,
        string? baselineTag,
        ILogger logger)
    {
        if (baselineTag is null)
        {
            return false;
        }

        var versionsPath = rootDirectory / DirectoryPackagesPropsFileName;

        if (!File.Exists(versionsPath))
        {
            return false;
        }

        var currentVersions = CentralPackageVersions.Load(versionsPath);
        var historicalVersions = LoadHistoricalCentralPackageVersions(rootDirectory, baselineTag);
        var projectReferences = ProjectPackageReferences.Load(project, rootDirectory);

        if (projectReferences.PackageReferences.IsEmpty)
        {
            return false;
        }

        var changedPackages = ImmutableHashSet.CreateBuilder<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var packageReference in projectReferences.PackageReferences)
        {
            if (changedPackages.Contains(packageReference.PackageId))
            {
                continue;
            }

            if (!IsCentralPackageChangeAffectingProject(packageReference, projectReferences.TargetFrameworks, historicalVersions, currentVersions))
            {
                continue;
            }

            _ = changedPackages.Add(packageReference.PackageId);
            logger.CentralPackageBump(project.Name, packageReference.PackageId);
        }

        return changedPackages.Count > 0;
    }

    static bool IsCentralPackageChangeAffectingProject(
        ProjectPackageReferences.PackageReferenceInfo packageReference,
        ImmutableArray<string> projectTargetFrameworks,
        CentralPackageVersions? historicalVersions,
        CentralPackageVersions currentVersions)
    {
        if (projectTargetFrameworks.IsEmpty)
        {
            return currentVersions.HasAnyEffectiveVersionChange(packageReference.PackageId, historicalVersions);
        }

        foreach (var targetFramework in projectTargetFrameworks)
        {
            if (!packageReference.TargetFrameworks.IsEmpty
                && !packageReference.TargetFrameworks.Contains(targetFramework, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            var historicalVersion = historicalVersions?.GetVersion(packageReference.PackageId, targetFramework);
            var currentVersion = currentVersions.GetVersion(packageReference.PackageId, targetFramework);

            if (!string.Equals(historicalVersion, currentVersion, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    static CentralPackageVersions? LoadHistoricalCentralPackageVersions(AbsolutePath rootDirectory, string baselineTag)
    {
        try
        {
            var output = GitTasksHelper.GitShow(rootDirectory, (RelativePath)DirectoryPackagesPropsFileName, baselineTag);
            var xmlContent = string.Join(Environment.NewLine, output.Select(outputLine => outputLine.Text));
            return CentralPackageVersions.Parse(xmlContent);
        }
        catch (Exception ex) when (ex is not ArgumentException)
        {
            return null;
        }
    }
}
