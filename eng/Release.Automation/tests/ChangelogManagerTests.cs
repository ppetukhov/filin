using Microsoft.Extensions.Logging.Abstractions;

using Nuke.Common.IO;

using Project = Nuke.Common.ProjectModel.Project;

namespace Release.Automation.Tests;

/// <summary>
/// Contains tests for <see cref="ChangelogManager"/> verifying release section generation and insertion.
/// </summary>
public class ChangelogManagerTests
{
    static readonly NullLogger Logger = NullLogger.Instance;
    static readonly DateOnly ReleaseDate = new(2026, 12, 20);

    [Fact]
    public async Task Update_ShouldGenerateGroupedSectionFromCommits_AndPreserveExistingSections()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        await ws.InitGitRepositoryAsync();

        var project = await CreateProjectAsync(ws, "CoreLib", "src/CoreLib");
        await ws.CreateFileCommitWithTagsAsync("src/CoreLib/CoreLib.csproj", "<Project />", "CoreLib-v1.0.0");

        await ws.CreateTextFileAsync("src/CoreLib/File.cs", "1");
        await ws.CommitAllAsync("feat(api): add new endpoint");

        await ws.CreateTextFileAsync("src/CoreLib/File.cs", "2");
        await ws.CommitAllAsync("fix: prevent crash");

        await ws.CreateTextFileAsync("src/CoreLib/File.cs", "3");
        await ws.CommitAllAsync("refactor(core)!: drop legacy API");

        await ws.CreateTextFileAsync("src/CoreLib/File.cs", "4");
        await ws.CommitAllAsync("sec: harden token validation");

        await ws.CreateTextFileAsync("src/CoreLib/File.cs", "5");
        await ws.CommitAllAsync("chore: update build");

        await ws.CreateTextFileAsync("src/CoreLib/File.cs", "6");
        await ws.CommitAllAsync("docs: update readme");

        var existingChangelog = """
            # Changelog

            ## [Unreleased]

            ## [CoreLib 0.9.0] - 2020-01-01

            ### Added
            - Old feature
            """;
        await ws.CreateTextFileAsync("CHANGELOG.md", existingChangelog);

        var context = ProjectReleaseContextBuilder.Create(project, ws.RootDirectory)
            .WithRelativePath("src/CoreLib")
            .WithCurrentVersion("1.0.0")
            .WithBaselineTag("CoreLib-v1.0.0")
            .WithBumpType(VersionBumpType.Minor)
            .WithChannel(ReleaseChannel.Stable);

        // Act
        ChangelogManager.Update(
            ws.RootDirectory,
            (RelativePath)"CHANGELOG.md",
            [context],
            ReleaseChannel.Stable,
            Logger,
            ReleaseDate);

        // Assert
        var expected = """
            # Changelog

            ## [Unreleased]

            ## [CoreLib 1.1.0] - 2026-12-20

            ### Added
            - **api:** add new endpoint

            ### Changed
            - **BREAKING:** **core:** drop legacy API

            ### Fixed
            - prevent crash

            ### Security
            - harden token validation

            ## [CoreLib 0.9.0] - 2020-01-01

            ### Added
            - Old feature
            """;

        var actual = (await File.ReadAllTextAsync(ws.RootDirectory / "CHANGELOG.md", TestContext.Current.CancellationToken)).Replace("\r\n", "\n", StringComparison.Ordinal).TrimEnd();
        Assert.Equal(expected.Replace("\r\n", "\n", StringComparison.Ordinal), actual);
    }

    [Fact]
    public async Task Update_ShouldUseMaintenanceReleaseFallback_WhenNoUserFacingCommitsExist()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        await ws.InitGitRepositoryAsync();

        var project = await CreateProjectAsync(ws, "CoreLib", "src/CoreLib");
        await ws.CreateFileCommitWithTagsAsync("src/CoreLib/CoreLib.csproj", "<Project />", "CoreLib-v1.0.0");

        await ws.CreateTextFileAsync("src/CoreLib/File.cs", "1");
        await ws.CommitAllAsync("chore: release Stable packages [skip ci]");

        await ws.CreateTextFileAsync("src/CoreLib/File.cs", "2");
        await ws.CommitAllAsync("docs: tweak comments");

        var context = ProjectReleaseContextBuilder.Create(project, ws.RootDirectory)
            .WithRelativePath("src/CoreLib")
            .WithCurrentVersion("1.0.0")
            .WithBaselineTag("CoreLib-v1.0.0")
            .WithBumpType(VersionBumpType.Patch)
            .WithChannel(ReleaseChannel.Stable);

        // Act
        ChangelogManager.Update(
            ws.RootDirectory,
            (RelativePath)"CHANGELOG.md",
            [context],
            ReleaseChannel.Stable,
            Logger,
            ReleaseDate);

        // Assert
        var actual = await File.ReadAllTextAsync(ws.RootDirectory / "CHANGELOG.md", TestContext.Current.CancellationToken);
        Assert.Contains("## [CoreLib 1.0.1] - 2026-12-20", actual, StringComparison.Ordinal);
        Assert.Contains("### Changed\n- Maintenance release.", actual.Replace("\r\n", "\n", StringComparison.Ordinal), StringComparison.Ordinal);
        Assert.DoesNotContain("release Stable packages", actual, StringComparison.Ordinal);
        Assert.DoesNotContain("tweak comments", actual, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Update_ShouldBeIdempotent_WhenCalledTwiceForSameVersion()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        await ws.InitGitRepositoryAsync();

        var project = await CreateProjectAsync(ws, "CoreLib", "src/CoreLib");
        await ws.CreateFileCommitWithTagsAsync("src/CoreLib/CoreLib.csproj", "<Project />", "CoreLib-v1.0.0");

        await ws.CreateTextFileAsync("src/CoreLib/File.cs", "1");
        await ws.CommitAllAsync("feat: add feature");

        var context = ProjectReleaseContextBuilder.Create(project, ws.RootDirectory)
            .WithRelativePath("src/CoreLib")
            .WithCurrentVersion("1.0.0")
            .WithBaselineTag("CoreLib-v1.0.0")
            .WithBumpType(VersionBumpType.Minor)
            .WithChannel(ReleaseChannel.Stable);

        // Act
        ChangelogManager.Update(ws.RootDirectory, (RelativePath)"CHANGELOG.md", [context], ReleaseChannel.Stable, Logger, ReleaseDate);
        var first = await File.ReadAllTextAsync(ws.RootDirectory / "CHANGELOG.md", TestContext.Current.CancellationToken);
        ChangelogManager.Update(ws.RootDirectory, (RelativePath)"CHANGELOG.md", [context], ReleaseChannel.Stable, Logger, ReleaseDate);
        var second = await File.ReadAllTextAsync(ws.RootDirectory / "CHANGELOG.md", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(first, second);
        Assert.Equal(2, second.Split("## [CoreLib 1.1.0]").Length);
    }

    [Theory]
    [InlineData((int)ReleaseChannel.Beta)]
    [InlineData((int)ReleaseChannel.Rc)]
    [InlineData((int)ReleaseChannel.Alpha)]
    public async Task Update_ShouldNotModifyChangelog_ForNonStableChannels(int channelValue)
    {
        var channel = (ReleaseChannel)channelValue;

        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        await ws.InitGitRepositoryAsync();

        var project = await CreateProjectAsync(ws, "CoreLib", "src/CoreLib");
        await ws.CreateFileCommitWithTagsAsync("src/CoreLib/CoreLib.csproj", "<Project />", "CoreLib-v1.0.0");

        await ws.CreateTextFileAsync("src/CoreLib/File.cs", "1");
        await ws.CommitAllAsync("feat: add feature");

        var original = "# Changelog\n\n## [Unreleased]\n";
        await ws.CreateTextFileAsync("CHANGELOG.md", original);

        var context = ProjectReleaseContextBuilder.Create(project, ws.RootDirectory)
            .WithRelativePath("src/CoreLib")
            .WithCurrentVersion("1.0.0")
            .WithBaselineTag("CoreLib-v1.0.0")
            .WithBumpType(VersionBumpType.Minor)
            .WithChannel(channel);

        // Act
        ChangelogManager.Update(ws.RootDirectory, (RelativePath)"CHANGELOG.md", [context], channel, Logger, ReleaseDate);

        // Assert
        var actual = await File.ReadAllTextAsync(ws.RootDirectory / "CHANGELOG.md", TestContext.Current.CancellationToken);
        Assert.Equal(original, actual);
    }

    [Fact]
    public async Task Update_ShouldCreateChangelogWithSectionsForMultiplePackages()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        await ws.InitGitRepositoryAsync();

        var firstProject = await CreateProjectAsync(ws, "First", "src/First");
        var secondProject = await CreateProjectAsync(ws, "Second", "src/Second");

        await ws.CreateFileCommitWithTagsAsync("src/First/First.csproj", "<Project />", "First-v1.0.0", "Second-v1.0.0");

        await ws.CreateTextFileAsync("src/First/File.cs", "feature");
        await ws.CommitAllAsync("feat: first feature");

        await ws.CreateTextFileAsync("src/Second/File.cs", "fix");
        await ws.CommitAllAsync("fix: second fix");

        var firstContext = ProjectReleaseContextBuilder.Create(firstProject, ws.RootDirectory)
            .WithRelativePath("src/First")
            .WithCurrentVersion("1.0.0")
            .WithBaselineTag("First-v1.0.0")
            .WithBumpType(VersionBumpType.Minor)
            .WithChannel(ReleaseChannel.Stable);

        var secondContext = ProjectReleaseContextBuilder.Create(secondProject, ws.RootDirectory)
            .WithRelativePath("src/Second")
            .WithCurrentVersion("1.0.0")
            .WithBaselineTag("Second-v1.0.0")
            .WithBumpType(VersionBumpType.Patch)
            .WithChannel(ReleaseChannel.Stable);

        // Act
        ChangelogManager.Update(
            ws.RootDirectory,
            (RelativePath)"CHANGELOG.md",
            [secondContext, firstContext],
            ReleaseChannel.Stable,
            Logger,
            ReleaseDate);

        // Assert
        var actual = (await File.ReadAllTextAsync(ws.RootDirectory / "CHANGELOG.md", TestContext.Current.CancellationToken)).Replace("\r\n", "\n", StringComparison.Ordinal);

        Assert.StartsWith("# Changelog\n", actual, StringComparison.Ordinal);
        Assert.Contains("## [Unreleased]", actual, StringComparison.Ordinal);
        Assert.Contains("## [First 1.1.0] - 2026-12-20\n\n### Added\n- first feature", actual, StringComparison.Ordinal);
        Assert.Contains("## [Second 1.0.1] - 2026-12-20\n\n### Fixed\n- second fix", actual, StringComparison.Ordinal);

        var firstIndex = actual.IndexOf("## [First 1.1.0]", StringComparison.Ordinal);
        var secondIndex = actual.IndexOf("## [Second 1.0.1]", StringComparison.Ordinal);
        Assert.True(firstIndex < secondIndex);

        var firstSectionEnd = secondIndex;
        var firstSection = actual[firstIndex..firstSectionEnd];
        Assert.DoesNotContain("second fix", firstSection, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Update_ShouldRecognizeBreakingChangeFooter()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        await ws.InitGitRepositoryAsync();

        var project = await CreateProjectAsync(ws, "CoreLib", "src/CoreLib");
        await ws.CreateFileCommitWithTagsAsync("src/CoreLib/CoreLib.csproj", "<Project />", "CoreLib-v1.0.0");

        await ws.CreateTextFileAsync("src/CoreLib/File.cs", "1");
        await ws.CommitAllWithBodyAsync("fix(core): adjust serializer", "BREAKING CHANGE: payload schema changed");

        var context = ProjectReleaseContextBuilder.Create(project, ws.RootDirectory)
            .WithRelativePath("src/CoreLib")
            .WithCurrentVersion("1.0.0")
            .WithBaselineTag("CoreLib-v1.0.0")
            .WithBumpType(VersionBumpType.Major)
            .WithChannel(ReleaseChannel.Stable);

        // Act
        ChangelogManager.Update(ws.RootDirectory, (RelativePath)"CHANGELOG.md", [context], ReleaseChannel.Stable, Logger, ReleaseDate);

        // Assert
        var actual = await File.ReadAllTextAsync(ws.RootDirectory / "CHANGELOG.md", TestContext.Current.CancellationToken);
        Assert.Contains("### Changed\n- **BREAKING:** **core:** adjust serializer", actual.Replace("\r\n", "\n", StringComparison.Ordinal), StringComparison.Ordinal);
    }

    [Fact]
    public async Task WriteReleaseNotes_ShouldWritePrereleaseNotes()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        await ws.InitGitRepositoryAsync();

        var project = await CreateProjectAsync(ws, "CoreLib", "src/CoreLib");
        await ws.CreateFileCommitWithTagsAsync("src/CoreLib/CoreLib.csproj", "<Project />", "CoreLib-v1.0.0");

        await ws.CreateTextFileAsync("src/CoreLib/File.cs", "1");
        await ws.CommitAllAsync("feat(core): add preview feature");

        var context = ProjectReleaseContextBuilder.Create(project, ws.RootDirectory)
            .WithRelativePath("src/CoreLib")
            .WithCurrentVersion("1.0.0")
            .WithBaselineTag("CoreLib-v1.0.0")
            .WithBumpType(VersionBumpType.Minor)
            .WithChannel(ReleaseChannel.Beta);

        // Act
        ChangelogManager.WriteReleaseNotes(ws.RootDirectory / "artifacts", [context], ReleaseChannel.Beta, Logger);

        // Assert
        var notesPath = ws.RootDirectory / "artifacts" / "release-notes" / "CoreLib-v1.1.0-beta.1.md";
        Assert.True(notesPath.FileExists());

        var actual = (await File.ReadAllTextAsync(notesPath, TestContext.Current.CancellationToken)).Replace("\r\n", "\n", StringComparison.Ordinal);
        Assert.Equal("### Added\n- **core:** add preview feature\n", actual);
    }

    [Fact]
    public async Task WriteReleaseNotes_ShouldNotWriteNotesForAlpha()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        await ws.InitGitRepositoryAsync();

        var project = await CreateProjectAsync(ws, "CoreLib", "src/CoreLib");
        await ws.CreateFileCommitWithTagsAsync("src/CoreLib/CoreLib.csproj", "<Project />", "CoreLib-v1.0.0");

        await ws.CreateTextFileAsync("src/CoreLib/File.cs", "1");
        await ws.CommitAllAsync("feat: add feature");

        var context = ProjectReleaseContextBuilder.Create(project, ws.RootDirectory)
            .WithRelativePath("src/CoreLib")
            .WithCurrentVersion("1.0.0")
            .WithBaselineTag("CoreLib-v1.0.0")
            .WithBumpType(VersionBumpType.Minor)
            .WithChannel(ReleaseChannel.Alpha);

        // Act
        ChangelogManager.WriteReleaseNotes(ws.RootDirectory / "artifacts", [context], ReleaseChannel.Alpha, Logger);

        // Assert
        Assert.False(Directory.Exists(ws.RootDirectory / "artifacts"));
    }

    [Fact]
    public async Task Update_ShouldUseLastStableTagAsBaseline_WhenBaselineTagIsPrerelease()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        await ws.InitGitRepositoryAsync();

        var project = await CreateProjectAsync(ws, "CoreLib", "src/CoreLib");
        await ws.CreateFileCommitWithTagsAsync("src/CoreLib/CoreLib.csproj", "<Project />", "CoreLib-v1.0.0");

        await ws.CreateTextFileAsync("src/CoreLib/File.cs", "1");
        await ws.CommitAllAsync("feat: pre-beta feature");
        await ws.CreateTagAsync("CoreLib-v1.1.0-beta.1");

        await ws.CreateTextFileAsync("src/CoreLib/File.cs", "2");
        await ws.CommitAllAsync("fix: post-beta fix");

        var context = ProjectReleaseContextBuilder.Create(project, ws.RootDirectory)
            .WithRelativePath("src/CoreLib")
            .WithCurrentVersion("1.1.0-beta.1")
            .WithBaselineTag("CoreLib-v1.1.0-beta.1")
            .WithBumpType(VersionBumpType.Minor)
            .WithChannel(ReleaseChannel.Stable);

        // Act
        ChangelogManager.Update(ws.RootDirectory, (RelativePath)"CHANGELOG.md", [context], ReleaseChannel.Stable, Logger, ReleaseDate);

        // Assert
        var actual = (await File.ReadAllTextAsync(ws.RootDirectory / "CHANGELOG.md", TestContext.Current.CancellationToken)).Replace("\r\n", "\n", StringComparison.Ordinal);
        Assert.Contains("## [CoreLib 1.1.0] - 2026-12-20", actual, StringComparison.Ordinal);
        Assert.Contains("- pre-beta feature", actual, StringComparison.Ordinal);
        Assert.Contains("- post-beta fix", actual, StringComparison.Ordinal);
    }

    static async Task<Project> CreateProjectAsync(TestWorkspace ws, string name, string relativeDirectory)
    {
        var projectPath = $"{relativeDirectory}/{name}.csproj";
        _ = await ws.CreateTextFileAsync(projectPath, "<Project />");

        var solution = await ws.CreateSolutionAsync([(name, projectPath)]);

        return solution.AllProjects.First(p => p.Name == name);
    }
}
