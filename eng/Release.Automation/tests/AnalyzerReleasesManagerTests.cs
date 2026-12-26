using Microsoft.Extensions.Logging.Abstractions;

namespace Release.Automation.Tests;

/// <summary>
/// Contains unit and integration tests for <see cref="AnalyzerReleasesManager"/> verifying analyzer release tracking analysis and promotion.
/// </summary>
public class AnalyzerReleasesManagerTests
{
    static readonly NullLogger Logger = NullLogger.Instance;

    #region DetermineHybridBumpType Tests

    [Fact]
    public async Task DetermineHybridBumpType_ShouldReturnNone_WhenNoAnalyzerReleaseFilesExist()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        var solution = await CreateSolutionAsync(ws, ("CoreLib", "src/CoreLib/CoreLib.csproj"));

        // Act
        var bumpType = AnalyzerReleasesManager.DetermineHybridBumpType(
            ws.RootDirectory,
            solution.AllProjects.First(p => p.Name == "CoreLib"),
            baselineTag: null);

        // Assert
        Assert.Equal(VersionBumpType.None, bumpType);
    }

    [Fact]
    public async Task DetermineHybridBumpType_ShouldReturnMinor_WhenUnshippedContainsNewRules()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        var unshippedContent = """
            ; Unshipped analyzer release

            ### New Rules

            Rule ID | Category | Severity | Notes
            --------|----------|----------|-------
            FILIN101 | Usage | Warning | MissingPartialModifier
            """;
        _ = await ws.CreateTextFileAsync("src/CoreLib/AnalyzerReleases.Unshipped.md", unshippedContent);
        var solution = await CreateSolutionAsync(ws, ("CoreLib", "src/CoreLib/CoreLib.csproj"));

        // Act
        var bumpType = AnalyzerReleasesManager.DetermineHybridBumpType(
            ws.RootDirectory,
            solution.AllProjects.First(p => p.Name == "CoreLib"),
            baselineTag: null);

        // Assert
        Assert.Equal(VersionBumpType.Minor, bumpType);
    }

    [Fact]
    public async Task DetermineHybridBumpType_ShouldReturnMinor_WhenUnshippedContainsChangedRules()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        var unshippedContent = """
            ### Changed Rules

            Rule ID | Category | Severity | Notes
            --------|----------|----------|-------
            FILIN101 | Design | Error | MissingPartialModifier
            """;
        _ = await ws.CreateTextFileAsync("src/CoreLib/AnalyzerReleases.Unshipped.md", unshippedContent);
        var solution = await CreateSolutionAsync(ws, ("CoreLib", "src/CoreLib/CoreLib.csproj"));

        // Act
        var bumpType = AnalyzerReleasesManager.DetermineHybridBumpType(
            ws.RootDirectory,
            solution.AllProjects.First(p => p.Name == "CoreLib"),
            baselineTag: null);

        // Assert
        Assert.Equal(VersionBumpType.Minor, bumpType);
    }

    [Fact]
    public async Task DetermineHybridBumpType_ShouldReturnMajor_WhenUnshippedContainsRemovedRules()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        var unshippedContent = """
            ### New Rules

            Rule ID | Category | Severity | Notes
            --------|----------|----------|-------
            FILIN101 | Usage | Warning | MissingPartialModifier

            ### Removed Rules

            Rule ID | Category | Severity | Notes
            --------|----------|----------|-------
            FILIN502 | Naming | Warning | InvalidTagName
            """;
        _ = await ws.CreateTextFileAsync("src/CoreLib/AnalyzerReleases.Unshipped.md", unshippedContent);
        var solution = await CreateSolutionAsync(ws, ("CoreLib", "src/CoreLib/CoreLib.csproj"));

        // Act
        var bumpType = AnalyzerReleasesManager.DetermineHybridBumpType(
            ws.RootDirectory,
            solution.AllProjects.First(p => p.Name == "CoreLib"),
            baselineTag: null);

        // Assert
        Assert.Equal(VersionBumpType.Major, bumpType);
    }

    [Fact]
    public async Task DetermineHybridBumpType_ShouldReturnNone_WhenUnshippedContainsOnlyCommentsAndEmptyTables()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        var unshippedContent = """
            ; Unshipped analyzer release

            ### New Rules

            Rule ID | Category | Severity | Notes
            --------|----------|----------|-------
            """;
        _ = await ws.CreateTextFileAsync("src/CoreLib/AnalyzerReleases.Unshipped.md", unshippedContent);
        var solution = await CreateSolutionAsync(ws, ("CoreLib", "src/CoreLib/CoreLib.csproj"));

        // Act
        var bumpType = AnalyzerReleasesManager.DetermineHybridBumpType(
            ws.RootDirectory,
            solution.AllProjects.First(p => p.Name == "CoreLib"),
            baselineTag: null);

        // Assert
        Assert.Equal(VersionBumpType.None, bumpType);
    }

    [Fact]
    public async Task DetermineHybridBumpType_ShouldReturnMinor_WhenShippedHasAddedRulesInGitDiff()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        await ws.InitGitRepositoryAsync();

        var initialShipped = """
            ; Shipped analyzer releases

            ## Release 1.0.0

            ### New Rules

            Rule ID | Category | Severity | Notes
            --------|----------|----------|-------
            FILIN101 | Usage | Warning | MissingPartialModifier

            """;
        await ws.CreateFileCommitWithTagsAsync("src/CoreLib/AnalyzerReleases.Shipped.md", initialShipped, "CoreLib-v1.0.0");

        var updatedShipped = initialShipped + """
            FILIN102 | Usage | Warning | MissingDeciderAttribute
            """;
        _ = await ws.CreateTextFileAsync("src/CoreLib/AnalyzerReleases.Shipped.md", updatedShipped);
        await ws.CommitAllAsync("add analyzer rule to shipped metadata");
        _ = await ws.CreateTextFileAsync("src/CoreLib/CoreLib.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\" />");
        var solution = await ws.CreateSolutionAsync([("CoreLib", "src/CoreLib/CoreLib.csproj")]);
        var project = solution.AllProjects.First(p => p.Name == "CoreLib");

        // Act
        var bumpType = AnalyzerReleasesManager.DetermineHybridBumpType(ws.RootDirectory, project, "CoreLib-v1.0.0");

        // Assert
        Assert.Equal(VersionBumpType.Minor, bumpType);
    }

    [Fact]
    public async Task DetermineHybridBumpType_ShouldReturnMajor_WhenShippedHasRemovedRulesInGitDiff()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        await ws.InitGitRepositoryAsync();

        var initialShipped = """
            ; Shipped analyzer releases

            ## Release 1.0.0

            ### New Rules

            Rule ID | Category | Severity | Notes
            --------|----------|----------|-------
            FILIN101 | Usage | Warning | MissingPartialModifier
            FILIN102 | Usage | Warning | MissingDeciderAttribute
            """;
        await ws.CreateFileCommitWithTagsAsync("src/CoreLib/AnalyzerReleases.Shipped.md", initialShipped, "CoreLib-v1.0.0");

        var updatedShipped = """
            ; Shipped analyzer releases

            ## Release 1.0.0

            ### New Rules

            Rule ID | Category | Severity | Notes
            --------|----------|----------|-------
            FILIN101 | Usage | Warning | MissingPartialModifier
            """;
        _ = await ws.CreateTextFileAsync("src/CoreLib/AnalyzerReleases.Shipped.md", updatedShipped);
        await ws.CommitAllAsync("remove analyzer rule from shipped metadata");
        _ = await ws.CreateTextFileAsync("src/CoreLib/CoreLib.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\" />");
        var solution = await ws.CreateSolutionAsync([("CoreLib", "src/CoreLib/CoreLib.csproj")]);
        var project = solution.AllProjects.First(p => p.Name == "CoreLib");

        // Act
        var bumpType = AnalyzerReleasesManager.DetermineHybridBumpType(ws.RootDirectory, project, "CoreLib-v1.0.0");

        // Assert
        Assert.Equal(VersionBumpType.Major, bumpType);
    }

    [Fact]
    public async Task DetermineHybridBumpType_ShouldFindAnalyzerReleasesInReferencedGeneratorProject()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        var solution = await CreateAnalyzerPackageSolutionAsync(ws);

        // Act
        var bumpType = AnalyzerReleasesManager.DetermineHybridBumpType(
            ws.RootDirectory,
            solution.AllProjects.First(p => p.Name == "Filin.Abstractions"),
            baselineTag: null);

        // Assert
        Assert.Equal(VersionBumpType.Minor, bumpType);
    }

    #endregion

    #region PromoteUnshippedToShipped Tests

    [Fact]
    public async Task PromoteUnshippedToShipped_ShouldDoNothing_WhenUnshippedFileDoesNotExist()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        var solution = await CreateSolutionAsync(ws, ("CoreLib", "src/CoreLib/CoreLib.csproj"));
        var project = solution.AllProjects.First(p => p.Name == "CoreLib");
        var shippedPath = project.Directory / "AnalyzerReleases.Shipped.md";

        // Act
        AnalyzerReleasesManager.PromoteUnshippedToShipped(project, "1.1.0", Logger);

        // Assert
        Assert.False(File.Exists(shippedPath));
    }

    [Fact]
    public async Task PromoteUnshippedToShipped_ShouldDoNothing_WhenUnshippedContainsOnlyCommentsAndEmptyTables()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        var unshippedContent = """
            ; Unshipped analyzer release

            ### New Rules

            Rule ID | Category | Severity | Notes
            --------|----------|----------|-------
            """;
        _ = await ws.CreateTextFileAsync("src/CoreLib/AnalyzerReleases.Unshipped.md", unshippedContent);
        var solution = await CreateSolutionAsync(ws, ("CoreLib", "src/CoreLib/CoreLib.csproj"));
        var project = solution.AllProjects.First(p => p.Name == "CoreLib");
        var shippedPath = project.Directory / "AnalyzerReleases.Shipped.md";

        // Act
        AnalyzerReleasesManager.PromoteUnshippedToShipped(project, "1.1.0", Logger);

        // Assert
        Assert.False(File.Exists(shippedPath));
    }

    [Fact]
    public async Task PromoteUnshippedToShipped_ShouldAppendReleaseSection_AndResetUnshippedFile()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        var shippedContent = """
            ; Shipped analyzer releases
            ; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

            ## Release 1.0.0

            ### New Rules

            Rule ID | Category | Severity | Notes
            --------|----------|----------|-------
            FILIN101 | Usage | Warning | MissingPartialModifier
            """;
        var unshippedContent = """
            ; Unshipped analyzer release
            ; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

            ### New Rules

            Rule ID | Category | Severity | Notes
            --------|----------|----------|-------
            FILIN201 | Usage | Warning | MissingDeciderAttribute

            ### Removed Rules

            Rule ID | Category | Severity | Notes
            --------|----------|----------|-------
            FILIN502 | Naming | Warning | InvalidTagName

            ### Changed Rules

            Rule ID | Category | Severity | Notes
            --------|----------|----------|-------
            FILIN202 | Usage | Error | MissingDeciderInterface
            """;

        _ = await ws.CreateTextFileAsync("src/CoreLib/AnalyzerReleases.Shipped.md", shippedContent);
        _ = await ws.CreateTextFileAsync("src/CoreLib/AnalyzerReleases.Unshipped.md", unshippedContent);
        var solution = await CreateSolutionAsync(ws, ("CoreLib", "src/CoreLib/CoreLib.csproj"));
        var project = solution.AllProjects.First(p => p.Name == "CoreLib");

        // Act
        AnalyzerReleasesManager.PromoteUnshippedToShipped(project, "1.1.0", Logger);

        // Assert
        var shippedText = await File.ReadAllTextAsync(project.Directory / "AnalyzerReleases.Shipped.md", TestContext.Current.CancellationToken);
        Assert.Contains("## Release 1.0.0", shippedText, StringComparison.Ordinal);
        Assert.Contains("FILIN101 | Usage | Warning | MissingPartialModifier", shippedText, StringComparison.Ordinal);
        Assert.Contains("## Release 1.1.0", shippedText, StringComparison.Ordinal);
        Assert.Contains("### New Rules", shippedText, StringComparison.Ordinal);
        Assert.Contains("FILIN201 | Usage | Warning | MissingDeciderAttribute", shippedText, StringComparison.Ordinal);
        Assert.Contains("### Removed Rules", shippedText, StringComparison.Ordinal);
        Assert.Contains("FILIN502 | Naming | Warning | InvalidTagName", shippedText, StringComparison.Ordinal);
        Assert.Contains("### Changed Rules", shippedText, StringComparison.Ordinal);
        Assert.Contains("FILIN202 | Usage | Error | MissingDeciderInterface", shippedText, StringComparison.Ordinal);
        Assert.True(
            shippedText.IndexOf("## Release 1.1.0", StringComparison.Ordinal)
            > shippedText.IndexOf("## Release 1.0.0", StringComparison.Ordinal));

        var unshippedLines = await File.ReadAllLinesAsync(project.Directory / "AnalyzerReleases.Unshipped.md", TestContext.Current.CancellationToken);
        Assert.All(unshippedLines, line => Assert.True(string.IsNullOrWhiteSpace(line) || line.StartsWith(';')));
        Assert.Contains("; Unshipped analyzer release", unshippedLines);
    }

    [Fact]
    public async Task PromoteUnshippedToShipped_ShouldCreateShippedFileWithHeader_WhenShippedFileDoesNotExist()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        var unshippedContent = """
            ; Unshipped analyzer release

            ### New Rules

            Rule ID | Category | Severity | Notes
            --------|----------|----------|-------
            FILIN201 | Usage | Warning | MissingDeciderAttribute
            """;
        _ = await ws.CreateTextFileAsync("src/CoreLib/AnalyzerReleases.Unshipped.md", unshippedContent);
        var solution = await CreateSolutionAsync(ws, ("CoreLib", "src/CoreLib/CoreLib.csproj"));
        var project = solution.AllProjects.First(p => p.Name == "CoreLib");

        // Act
        AnalyzerReleasesManager.PromoteUnshippedToShipped(project, "2.0.0", Logger);

        // Assert
        var shippedLines = await File.ReadAllLinesAsync(project.Directory / "AnalyzerReleases.Shipped.md", TestContext.Current.CancellationToken);
        Assert.Equal("; Shipped analyzer releases", shippedLines[0]);
        Assert.Contains("## Release 2.0.0", shippedLines);
        Assert.Contains("FILIN201 | Usage | Warning | MissingDeciderAttribute", shippedLines);
    }

    [Fact]
    public async Task PromoteUnshippedToShipped_ShouldThrow_WhenShippedAlreadyContainsReleaseVersion()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        var shippedContent = """
            ; Shipped analyzer releases

            ## Release 1.1.0

            ### New Rules

            Rule ID | Category | Severity | Notes
            --------|----------|----------|-------
            FILIN101 | Usage | Warning | MissingPartialModifier
            """;
        var unshippedContent = """
            ; Unshipped analyzer release

            ### New Rules

            Rule ID | Category | Severity | Notes
            --------|----------|----------|-------
            FILIN201 | Usage | Warning | MissingDeciderAttribute
            """;
        _ = await ws.CreateTextFileAsync("src/CoreLib/AnalyzerReleases.Shipped.md", shippedContent);
        _ = await ws.CreateTextFileAsync("src/CoreLib/AnalyzerReleases.Unshipped.md", unshippedContent);
        var solution = await CreateSolutionAsync(ws, ("CoreLib", "src/CoreLib/CoreLib.csproj"));
        var project = solution.AllProjects.First(p => p.Name == "CoreLib");

        // Act & Assert
        _ = Assert.Throws<InvalidOperationException>(
            () => AnalyzerReleasesManager.PromoteUnshippedToShipped(project, "1.1.0", Logger));
    }

    [Fact]
    public async Task PromoteUnshippedToShipped_ShouldPromoteFilesInReferencedGeneratorProject()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        var solution = await CreateAnalyzerPackageSolutionAsync(ws);
        var project = solution.AllProjects.First(p => p.Name == "Filin.Abstractions");

        // Act
        AnalyzerReleasesManager.PromoteUnshippedToShipped(project, "2.0.0", Logger);

        // Assert
        var shippedPath = ws.RootDirectory / "src/Filin.Abstractions/gen/Filin.Generators/AnalyzerReleases.Shipped.md";
        var unshippedPath = ws.RootDirectory / "src/Filin.Abstractions/gen/Filin.Generators/AnalyzerReleases.Unshipped.md";
        var shippedText = await File.ReadAllTextAsync(shippedPath, TestContext.Current.CancellationToken);
        Assert.Contains("## Release 2.0.0", shippedText, StringComparison.Ordinal);
        Assert.Contains("FILIN201 | Usage | Warning | MissingDeciderAttribute", shippedText, StringComparison.Ordinal);

        var unshippedLines = await File.ReadAllLinesAsync(unshippedPath, TestContext.Current.CancellationToken);
        Assert.DoesNotContain(unshippedLines, line => line.Contains("FILIN201", StringComparison.Ordinal));
    }

    #endregion

    static async Task<Nuke.Common.ProjectModel.Solution> CreateSolutionAsync(TestWorkspace ws, params (string Name, string RelativePath)[] projects)
    {
        foreach (var (_, relativePath) in projects)
        {
            _ = await ws.CreateTextFileAsync(relativePath, "<Project Sdk=\"Microsoft.NET.Sdk\" />");
        }

        return await ws.CreateSolutionAsync(projects);
    }

    static async Task<Nuke.Common.ProjectModel.Solution> CreateAnalyzerPackageSolutionAsync(TestWorkspace ws)
    {
        var packageProject = """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <IsPackable>true</IsPackable>
              </PropertyGroup>
              <Target Name="PackInternalAnalyzers">
                <MSBuild Projects="..\gen\Filin.Generators\Filin.Generators.csproj" Targets="Build" />
              </Target>
            </Project>
            """;
        var generatorProject = """
            <Project Sdk="Microsoft.NET.Sdk">
              <ItemGroup>
                <AdditionalFiles Include="AnalyzerReleases.Shipped.md" />
                <AdditionalFiles Include="AnalyzerReleases.Unshipped.md" />
              </ItemGroup>
            </Project>
            """;
        var unshippedContent = """
            ; Unshipped analyzer release

            ### New Rules

            Rule ID | Category | Severity | Notes
            --------|----------|----------|-------
            FILIN201 | Usage | Warning | MissingDeciderAttribute
            """;

        _ = await ws.CreateTextFileAsync("src/Filin.Abstractions/src/Filin.Abstractions.csproj", packageProject);
        _ = await ws.CreateTextFileAsync("src/Filin.Abstractions/gen/Filin.Generators/Filin.Generators.csproj", generatorProject);
        _ = await ws.CreateTextFileAsync(
            "src/Filin.Abstractions/gen/Filin.Generators/AnalyzerReleases.Shipped.md",
            "; Shipped analyzer releases\n");
        _ = await ws.CreateTextFileAsync(
            "src/Filin.Abstractions/gen/Filin.Generators/AnalyzerReleases.Unshipped.md",
            unshippedContent);

        return await ws.CreateSolutionAsync([("Filin.Abstractions", "src/Filin.Abstractions/src/Filin.Abstractions.csproj")]);
    }
}
