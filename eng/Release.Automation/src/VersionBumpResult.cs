using System.Collections.Immutable;

namespace Release.Automation;

sealed record VersionBumpResult(
    ImmutableList<ProjectReleaseContext> ProjectsToPack,
    ImmutableList<ProjectReleaseContext> PackableProjects);
