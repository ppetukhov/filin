using Microsoft.Extensions.Logging.Abstractions;

using Nuke.Common.IO;

namespace Release.Automation.Tests;

/// <summary>
/// Contains unit and integration tests for <see cref="VersionBumpProcessor"/>.
/// </summary>
public class VersionBumpProcessorTests
{
    static readonly NullLogger Logger = NullLogger.Instance;

    #region Unit Tests: Central Package Versions

    [Fact]
    public void CentralPackageVersions_ResolvesTargetFrameworkSpecificVersions()
    {
        var versions = CentralPackageVersions.Parse("""
            <Project>
              <ItemGroup>
                <PackageVersion Include="Shared" Version="1.0.0" />
              </ItemGroup>
              <ItemGroup Condition="'$(TargetFramework)' == 'net10.0'">
                <PackageVersion Include="Microsoft.Extensions.Options" Version="10.0.16" />
              </ItemGroup>
              <ItemGroup Condition="'$(TargetFramework)' == 'net11.0'">
                <PackageVersion Include="Microsoft.Extensions.Options" Version="11.0.1" />
              </ItemGroup>
            </Project>
            """);

        Assert.Equal("1.0.0", versions.GetVersion("Shared", "net10.0"));
        Assert.Equal("1.0.0", versions.GetVersion("Shared", "net11.0"));
        Assert.Equal("10.0.16", versions.GetVersion("Microsoft.Extensions.Options", "net10.0"));
        Assert.Equal("11.0.1", versions.GetVersion("Microsoft.Extensions.Options", "net11.0"));
        Assert.Null(versions.GetVersion("Microsoft.Extensions.Options", "net9.0"));
    }

    [Fact]
    public void CentralPackageVersions_RejectsUnsupportedConditions()
    {
        _ = Assert.Throws<InvalidDataException>(() => CentralPackageVersions.Parse("""
            <Project>
              <ItemGroup Condition="'$(Configuration)' == 'Release'">
                <PackageVersion Include="Newtonsoft.Json" Version="13.0.3" />
              </ItemGroup>
            </Project>
            """));
    }

    [Theory]
    [InlineData("'$(TargetFramework)' == 'net10.0'", "net10.0")]
    [InlineData("'$(TargetFramework)' == 'net10.0' Or '$(TargetFramework)' == 'net11.0'", "net11.0")]
    public void TargetFrameworkCondition_SupportsEqualityAndOr(string condition, string expectedTargetFramework)
    {
        var targetFrameworks = TargetFrameworkCondition.Parse(condition);

        Assert.Contains(expectedTargetFramework, targetFrameworks);
    }

    [Fact]
    public async Task ProjectPackageReferences_ResolvesRepositoryPropertiesAndConditionalReferences()
    {
        using var ws = TestWorkspace.CreateWorkspace();
        await ws.InitGitRepositoryAsync();

        _ = await ws.CreateTextFileAsync("Directory.Build.props", """
            <Project>
              <PropertyGroup>
                <ImportDirectoryBuildProps>false</ImportDirectoryBuildProps>
                <FilinRoot>$(MSBuildThisFileDirectory)</FilinRoot>
              </PropertyGroup>
              <Import Project="$(FilinRoot)eng/msbuild/Repository.Build.props" />
            </Project>
            """);

        _ = await ws.CreateTextFileAsync("eng/msbuild/Repository.Build.props", """
            <Project>
              <PropertyGroup>
                <NetCurrent>net11.0</NetCurrent>
                <NetMinimum>net10.0</NetMinimum>
              </PropertyGroup>
            </Project>
            """);

        _ = await ws.CreateTextFileAsync("src/Lib/Lib.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <IsPackable>true</IsPackable>
                <TargetFrameworks>$(NetCurrent);$(NetMinimum)</TargetFrameworks>
              </PropertyGroup>
              <ItemGroup>
                <PackageReference Include="Shared.Package" />
              </ItemGroup>
              <ItemGroup Condition="'$(TargetFramework)' == 'net10.0'">
                <PackageReference Include="Net10.Package" />
              </ItemGroup>
            </Project>
            """);

        var solution = await ws.CreateSolutionAsync([("Lib", "src/Lib/Lib.csproj")]);

        var references = ProjectPackageReferences.Load(solution.AllProjects.Single(), ws.RootDirectory);

        Assert.Equal(["net11.0", "net10.0"], references.TargetFrameworks);
        Assert.Equal(["Shared.Package", "Net10.Package"], references.PackageReferences.Select(static reference => reference.PackageId));
        Assert.True(references.PackageReferences[0].TargetFrameworks.IsEmpty);
        Assert.Equal(["net10.0"], references.PackageReferences[1].TargetFrameworks);
    }

    #endregion

    #region Integration Tests: Execute Pipeline

    [Fact]
    public async Task Execute_ShouldDetectNewProject_AndInitializeVersionInVersionsProps()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        await ws.InitGitRepositoryAsync();

        var csprojContent = """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <IsPackable>true</IsPackable>
              </PropertyGroup>
            </Project>
            """;
        _ = await ws.CreateTextFileAsync("src/NewLib/NewLib.csproj", csprojContent);
        var solution = await ws.CreateSolutionAsync([("NewLib", "src/NewLib/NewLib.csproj")]);

        await ws.CommitAllAsync("Add project files");

        // Act
        var activeProjects = VersionBumpProcessor.Execute(
            [.. solution.AllProjects],
            ws.RootDirectory,
            versionsPropsFile: (RelativePath)"eng/Versions.props",
            channel: ReleaseChannel.Stable,
            promoteToMajor: false,
            forceProjects: [],
            logger: Logger);

        // Assert
        var item = Assert.Single(activeProjects);
        var ctx = item;
        Assert.True(ctx.IsNewProject);
        Assert.Equal("0.1.0", ctx.CalculatedVersion);

        // Verify Versions.props was written to disk
        var versionsPropsPath = ws.RootDirectory / "eng/Versions.props";
        Assert.True(File.Exists(versionsPropsPath));
        var doc = VersionsPropsDocument.LoadOrCreate(versionsPropsPath);
        Assert.Equal("0.1.0", doc.GetVersion("NewLib"));
    }

    [Fact]
    public async Task Execute_ShouldTriggerCascadePatch_WhenDependencyHasMajorBump()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        await ws.InitGitRepositoryAsync();

        _ = await ws.CreateTextFileAsync("src/CoreLib/CoreLib.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><IsPackable>true</IsPackable></PropertyGroup></Project>");

        var appCsprojContent = """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <IsPackable>true</IsPackable>
              </PropertyGroup>
              <ItemGroup>
                <ProjectReference Include="../CoreLib/CoreLib.csproj" />
              </ItemGroup>
            </Project>
            """;
        _ = await ws.CreateTextFileAsync("src/AppLib/AppLib.csproj", appCsprojContent);

        var baselineVersionsXml = """
            <Project>
              <PropertyGroup>
                <CoreLibVersion>1.0.0</CoreLibVersion>
                <AppLibVersion>1.0.0</AppLibVersion>
              </PropertyGroup>
            </Project>
            """;
        await ws.CreateFileCommitWithTagsAsync("eng/Versions.props", baselineVersionsXml, "CoreLib-v1.0.0", "AppLib-v1.0.0");

        var solution = await ws.CreateSolutionAsync([("CoreLib", "src/CoreLib/CoreLib.csproj"), ("AppLib", "src/AppLib/AppLib.csproj")]);

        // Commit breaking change (!:) in CoreLib
        await ws.CreateTextFileAsync("src/CoreLib/Class1.cs", "// Breaking API change");
        await ws.CommitAllAsync("feat(CoreLib)!: breaking change");

        // Act
        var activeProjects = VersionBumpProcessor.Execute(
            [.. solution.AllProjects],
            ws.RootDirectory,
            versionsPropsFile: (RelativePath)"eng/Versions.props",
            channel: ReleaseChannel.Stable,
            promoteToMajor: false,
            forceProjects: [],
            logger: Logger);

        // Assert
        var coreCtx = activeProjects.First(p => p.Project.Name == "CoreLib");
        var appCtx = activeProjects.First(p => p.Project.Name == "AppLib");

        Assert.Equal(VersionBumpType.Major, coreCtx.BumpType);
        Assert.Equal(VersionBumpType.Patch, appCtx.BumpType);
        Assert.True(appCtx.HasSecurityFix);
    }

    [Fact]
    public async Task Execute_ShouldFail_WhenForcedProjectDependenciesHaveNotUpdated()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        await ws.InitGitRepositoryAsync();

        _ = await ws.CreateTextFileAsync("src/CoreLib/CoreLib.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><IsPackable>true</IsPackable></PropertyGroup></Project>");

        var appCsprojContent = """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <IsPackable>true</IsPackable>
              </PropertyGroup>
              <ItemGroup>
                <ProjectReference Include="../CoreLib/CoreLib.csproj" />
              </ItemGroup>
            </Project>
            """;
        _ = await ws.CreateTextFileAsync("src/AppLib/AppLib.csproj", appCsprojContent);

        var baselineVersionsXml = """
            <Project>
              <PropertyGroup>
                <CoreLibVersion>1.0.0</CoreLibVersion>
                <AppLibVersion>1.0.0</AppLibVersion>
              </PropertyGroup>
            </Project>
            """;

        await ws.CreateFileCommitWithTagsAsync("eng/Versions.props", baselineVersionsXml, "CoreLib-v1.0.0", "AppLib-v1.0.0");

        var solution = await ws.CreateSolutionAsync([("CoreLib", "src/CoreLib/CoreLib.csproj"), ("AppLib", "src/AppLib/AppLib.csproj")]);

        await ws.CommitAllAsync("Initial project setup");

        // Act
        var exception = Assert.Throws<InvalidOperationException>(() =>
            VersionBumpProcessor.Execute(
                [.. solution.AllProjects],
                ws.RootDirectory,
                versionsPropsFile: (RelativePath)"eng/Versions.props",
                channel: ReleaseChannel.Stable,
                promoteToMajor: false,
                forceProjects: ["AppLib"],
                logger: Logger));

        // Assert
        Assert.Contains("Forced release was not applied to", exception.Message, StringComparison.Ordinal);
        Assert.Contains("AppLib", exception.Message, StringComparison.Ordinal);
        var versionsPropsText = await File.ReadAllTextAsync(
            ws.RootDirectory / "eng/Versions.props",
            TestContext.Current.CancellationToken);
        Assert.Contains("<AppLibVersion>1.0.0</AppLibVersion>", versionsPropsText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Execute_ShouldFail_WhenStandaloneForcedProjectHasNoChanges()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        await ws.InitGitRepositoryAsync();

        _ = await ws.CreateTextFileAsync(
            "src/Filin.Abstractions/src/Filin.Abstractions.csproj",
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><IsPackable>true</IsPackable></PropertyGroup></Project>");

        var baselineVersionsXml = """
            <Project>
              <PropertyGroup>
                <FilinAbstractionsVersion>0.5.1</FilinAbstractionsVersion>
              </PropertyGroup>
            </Project>
            """;

        await ws.CreateFileCommitWithTagsAsync(
            "eng/Versions.props",
            baselineVersionsXml,
            "Filin.Abstractions-v0.5.1");

        var solution = await ws.CreateSolutionAsync([
            ("Filin.Abstractions", "src/Filin.Abstractions/src/Filin.Abstractions.csproj")
        ]);
        await ws.CommitAllAsync("Initial project setup");

        // Act
        var exception = Assert.Throws<InvalidOperationException>(() =>
            VersionBumpProcessor.Execute(
                [.. solution.AllProjects],
                ws.RootDirectory,
                versionsPropsFile: (RelativePath)"eng/Versions.props",
                channel: ReleaseChannel.Stable,
                promoteToMajor: false,
                forceProjects: ["Filin.Abstractions"],
                logger: Logger));

        // Assert
        Assert.Contains("Filin.Abstractions", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Execute_ShouldFail_WhenForcedProjectIsUnknown()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        await ws.InitGitRepositoryAsync();

        _ = await ws.CreateTextFileAsync(
            "src/CoreLib/CoreLib.csproj",
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><IsPackable>true</IsPackable></PropertyGroup></Project>");

        var baselineVersionsXml = """
            <Project>
              <PropertyGroup>
                <CoreLibVersion>1.0.0</CoreLibVersion>
              </PropertyGroup>
            </Project>
            """;

        await ws.CreateFileCommitWithTagsAsync("eng/Versions.props", baselineVersionsXml, "CoreLib-v1.0.0");
        var solution = await ws.CreateSolutionAsync([("CoreLib", "src/CoreLib/CoreLib.csproj")]);
        await ws.CommitAllAsync("Initial project setup");

        // Act
        var exception = Assert.Throws<InvalidOperationException>(() =>
            VersionBumpProcessor.Execute(
                [.. solution.AllProjects],
                ws.RootDirectory,
                versionsPropsFile: (RelativePath)"eng/Versions.props",
                channel: ReleaseChannel.Stable,
                promoteToMajor: false,
                forceProjects: ["MissingLib"],
                logger: Logger));

        // Assert
        Assert.Contains("MissingLib", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Execute_ShouldApplyForceProject_WhenDependencyHasUpdated()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        await ws.InitGitRepositoryAsync();

        _ = await ws.CreateTextFileAsync(
            "src/CoreLib/CoreLib.csproj",
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><IsPackable>true</IsPackable></PropertyGroup></Project>");

        var appCsprojContent = """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <IsPackable>true</IsPackable>
              </PropertyGroup>
              <ItemGroup>
                <ProjectReference Include="../CoreLib/CoreLib.csproj" />
              </ItemGroup>
            </Project>
            """;
        _ = await ws.CreateTextFileAsync("src/AppLib/AppLib.csproj", appCsprojContent);

        var baselineVersionsXml = """
            <Project>
              <PropertyGroup>
                <CoreLibVersion>1.0.0</CoreLibVersion>
                <AppLibVersion>1.0.0</AppLibVersion>
              </PropertyGroup>
            </Project>
            """;
        await ws.CreateFileCommitWithTagsAsync(
            "eng/Versions.props",
            baselineVersionsXml,
            "CoreLib-v1.0.0",
            "AppLib-v1.0.0");

        var solution = await ws.CreateSolutionAsync([
            ("CoreLib", "src/CoreLib/CoreLib.csproj"),
            ("AppLib", "src/AppLib/AppLib.csproj")
        ]);

        _ = await ws.CreateTextFileAsync("src/CoreLib/Class1.cs", "// Core change");
        await ws.CommitAllAsync("fix: update core library");

        // Act
        var activeProjects = VersionBumpProcessor.Execute(
            [.. solution.AllProjects],
            ws.RootDirectory,
            versionsPropsFile: (RelativePath)"eng/Versions.props",
            channel: ReleaseChannel.Stable,
            promoteToMajor: false,
            forceProjects: ["AppLib"],
            logger: Logger);

        // Assert
        var coreCtx = activeProjects.Single(project => project.Project.Name == "CoreLib");
        Assert.Equal(VersionBumpType.Patch, coreCtx.BumpType);

        var appCtx = activeProjects.Single(project => project.Project.Name == "AppLib");
        Assert.Equal(VersionBumpType.Patch, appCtx.BumpType);
        Assert.Equal("1.0.1", appCtx.CalculatedVersion);
    }

    #endregion

    #region Integration Tests: Breaking Change Commits

    [Fact]
    public async Task Execute_ShouldAssignMajorBump_WhenCommitHeaderContainsExclamationPoint()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        await ws.InitGitRepositoryAsync();

        _ = await ws.CreateTextFileAsync("src/CoreLib/CoreLib.csproj",
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><IsPackable>true</IsPackable></PropertyGroup></Project>");

        var baselineVersionsXml = """
            <Project>
              <PropertyGroup>
                <CoreLibVersion>1.0.0</CoreLibVersion>
              </PropertyGroup>
            </Project>
            """;

        await ws.CreateFileCommitWithTagsAsync("eng/Versions.props", baselineVersionsXml, "CoreLib-v1.0.0");
        var solution = await ws.CreateSolutionAsync([("CoreLib", "src/CoreLib/CoreLib.csproj")]);

        // Commit header with '!:' breaking change marker
        await ws.CreateTextFileAsync("src/CoreLib/Class1.cs", "// Updated signature");
        await ws.CommitAllAsync("refactor(CoreLib)!: redesign core interfaces");

        // Act
        var activeProjects = VersionBumpProcessor.Execute(
            [.. solution.AllProjects],
            ws.RootDirectory,
            versionsPropsFile: (RelativePath)"eng/Versions.props",
            channel: ReleaseChannel.Stable,
            promoteToMajor: false,
            forceProjects: [],
            logger: Logger);

        // Assert
        var coreCtx = Assert.Single(activeProjects);
        Assert.Equal(VersionBumpType.Major, coreCtx.BumpType);
        Assert.Equal("2.0.0", coreCtx.CalculatedVersion);
    }

    [Fact]
    public async Task Execute_ShouldAssignMajorBump_WhenCommitFooterContainsBreakingChangeText()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        await ws.InitGitRepositoryAsync();

        _ = await ws.CreateTextFileAsync("src/CoreLib/CoreLib.csproj",
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><IsPackable>true</IsPackable></PropertyGroup></Project>");

        var baselineVersionsXml = """
            <Project>
              <PropertyGroup>
                <CoreLibVersion>1.0.0</CoreLibVersion>
              </PropertyGroup>
            </Project>
            """;

        await ws.CreateFileCommitWithTagsAsync("eng/Versions.props", baselineVersionsXml, "CoreLib-v1.0.0");
        var solution = await ws.CreateSolutionAsync([("CoreLib", "src/CoreLib/CoreLib.csproj")]);

        // Commit with BREAKING CHANGE text in message body/footer
        var commitMessage = """
            feat(CoreLib): remove legacy serialization method

            BREAKING CHANGE: Removed SerializeToXml method from CoreLib API.
            """;

        await ws.CreateTextFileAsync("src/CoreLib/Serializer.cs", "// Removed legacy method");
        await ws.CommitAllAsync(commitMessage);

        // Act
        var activeProjects = VersionBumpProcessor.Execute(
            [.. solution.AllProjects],
            ws.RootDirectory,
            versionsPropsFile: (RelativePath)"eng/Versions.props",
            channel: ReleaseChannel.Stable,
            promoteToMajor: false,
            forceProjects: [],
            logger: Logger);

        // Assert
        var coreCtx = Assert.Single(activeProjects);
        Assert.Equal(VersionBumpType.Major, coreCtx.BumpType);
        Assert.Equal("2.0.0", coreCtx.CalculatedVersion);
    }

    [Fact]
    public async Task Execute_ShouldAssignMinorBump_WhenCommitIsStandardFeatureWithoutBreakingChange()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        await ws.InitGitRepositoryAsync();

        _ = await ws.CreateTextFileAsync("src/CoreLib/CoreLib.csproj",
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><IsPackable>true</IsPackable></PropertyGroup></Project>");

        var baselineVersionsXml = """
            <Project>
              <PropertyGroup>
                <CoreLibVersion>1.0.0</CoreLibVersion>
              </PropertyGroup>
            </Project>
            """;

        await ws.CreateFileCommitWithTagsAsync("eng/Versions.props", baselineVersionsXml, "CoreLib-v1.0.0");
        var solution = await ws.CreateSolutionAsync([("CoreLib", "src/CoreLib/CoreLib.csproj")]);

        // Standard feature commit without breaking change
        await ws.CreateTextFileAsync("src/CoreLib/NewFeature.cs", "// Non-breaking additive change");
        await ws.CommitAllAsync("feat(CoreLib): add new helper methods");

        // Act
        var activeProjects = VersionBumpProcessor.Execute(
            [.. solution.AllProjects],
            ws.RootDirectory,
            versionsPropsFile: (RelativePath)"eng/Versions.props",
            channel: ReleaseChannel.Stable,
            promoteToMajor: false,
            forceProjects: [],
            logger: Logger);

        // Assert
        var coreCtx = Assert.Single(activeProjects);
        Assert.Equal(VersionBumpType.Minor, coreCtx.BumpType);
        Assert.Equal("1.1.0", coreCtx.CalculatedVersion);
    }

    [Fact]
    public async Task Execute_ShouldTriggerCascadePatch_WhenDependencyHasBreakingChangeFooter()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        await ws.InitGitRepositoryAsync();

        _ = await ws.CreateTextFileAsync("src/CoreLib/CoreLib.csproj",
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><IsPackable>true</IsPackable></PropertyGroup></Project>");

        var appCsprojContent = """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><IsPackable>true</IsPackable></PropertyGroup>
              <ItemGroup>
                <ProjectReference Include="../CoreLib/CoreLib.csproj" />
              </ItemGroup>
            </Project>
            """;
        _ = await ws.CreateTextFileAsync("src/AppLib/AppLib.csproj", appCsprojContent);

        var baselineVersionsXml = """
            <Project>
              <PropertyGroup>
                <CoreLibVersion>1.0.0</CoreLibVersion>
                <AppLibVersion>1.0.0</AppLibVersion>
              </PropertyGroup>
            </Project>
            """;

        await ws.CreateFileCommitWithTagsAsync("eng/Versions.props", baselineVersionsXml, "CoreLib-v1.0.0", "AppLib-v1.0.0");
        var solution = await ws.CreateSolutionAsync([("CoreLib", "src/CoreLib/CoreLib.csproj"), ("AppLib", "src/AppLib/AppLib.csproj")]);

        // Breaking change via footer in CoreLib
        var commitMessage = """
            fix(CoreLib): alter public behavior

            BREAKING-CHANGE: Return value format has changed.
            """;

        await ws.CreateTextFileAsync("src/CoreLib/Class1.cs", "// Updated implementation");
        await ws.CommitAllAsync(commitMessage);

        // Act
        var activeProjects = VersionBumpProcessor.Execute(
            [.. solution.AllProjects],
            ws.RootDirectory,
            versionsPropsFile: (RelativePath)"eng/Versions.props",
            channel: ReleaseChannel.Stable,
            promoteToMajor: false,
            forceProjects: [],
            logger: Logger);

        // Assert
        var coreCtx = activeProjects.First(p => p.Project.Name == "CoreLib");
        var appCtx = activeProjects.First(p => p.Project.Name == "AppLib");

        Assert.Equal(VersionBumpType.Major, coreCtx.BumpType);
        Assert.Equal(VersionBumpType.Patch, appCtx.BumpType);
        Assert.True(appCtx.HasSecurityFix);
    }

    #endregion

    [Fact]
    public async Task Execute_ShouldPropagateCascadePatch_ThroughDeepDependencyChain()
    {
        // Arrange (Graph: CoreLib -> ServiceLib -> AppHost)
        using var ws = TestWorkspace.CreateWorkspace();
        await ws.InitGitRepositoryAsync();

        // 1. Create projects
        _ = await ws.CreateTextFileAsync("src/CoreLib/CoreLib.csproj",
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><IsPackable>true</IsPackable></PropertyGroup></Project>");

        _ = await ws.CreateTextFileAsync("src/ServiceLib/ServiceLib.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><IsPackable>true</IsPackable></PropertyGroup>
              <ItemGroup>
                <ProjectReference Include="../CoreLib/CoreLib.csproj" />
              </ItemGroup>
            </Project>
            """);

        _ = await ws.CreateTextFileAsync("src/AppHost/AppHost.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><IsPackable>true</IsPackable></PropertyGroup>
              <ItemGroup>
                <ProjectReference Include="../ServiceLib/ServiceLib.csproj" />
              </ItemGroup>
            </Project>
            """);

        var baselineVersionsXml = """
            <Project>
              <PropertyGroup>
                <CoreLibVersion>1.0.0</CoreLibVersion>
                <ServiceLibVersion>1.0.0</ServiceLibVersion>
                <AppHostVersion>1.0.0</AppHostVersion>
              </PropertyGroup>
            </Project>
            """;

        // 2. Add base tags
        await ws.CreateFileCommitWithTagsAsync("eng/Versions.props", baselineVersionsXml,
            "CoreLib-v1.0.0", "ServiceLib-v1.0.0", "AppHost-v1.0.0");

        var solution = await ws.CreateSolutionAsync([
            ("CoreLib", "src/CoreLib/CoreLib.csproj"),
            ("ServiceLib", "src/ServiceLib/ServiceLib.csproj"),
            ("AppHost", "src/AppHost/AppHost.csproj")
        ]);

        // 3. Major commit (!:) for CoreLib
        await ws.CreateTextFileAsync("src/CoreLib/CoreLibApi.cs", "// Breaking API change");
        await ws.CommitAllAsync("feat(CoreLib)!: breaking change in core infrastructure");

        // Act
        var activeProjects = VersionBumpProcessor.Execute(
            [.. solution.AllProjects],
            ws.RootDirectory,
            versionsPropsFile: (RelativePath)"eng/Versions.props",
            channel: ReleaseChannel.Stable,
            promoteToMajor: false,
            forceProjects: [],
            logger: Logger);

        // Assert
        Assert.Equal(3, activeProjects.Count);

        var coreCtx = activeProjects.First(p => p.Project.Name == "CoreLib");
        var serviceCtx = activeProjects.First(p => p.Project.Name == "ServiceLib");
        var appHostCtx = activeProjects.First(p => p.Project.Name == "AppHost");

        // CoreLib -> Major
        Assert.Equal(VersionBumpType.Major, coreCtx.BumpType);
        Assert.Equal("2.0.0", coreCtx.CalculatedVersion);

        // ServiceLib -> Cascade Patch (from CoreLib)
        Assert.Equal(VersionBumpType.Patch, serviceCtx.BumpType);
        Assert.Equal("1.0.1", serviceCtx.CalculatedVersion);

        // AppHost -> Cascade Patch (from ServiceLib)
        Assert.Equal(VersionBumpType.Patch, appHostCtx.BumpType);
        Assert.Equal("1.0.1", appHostCtx.CalculatedVersion);
    }

    [Fact]
    public async Task Execute_ShouldHandleDiamondDependencyGraph_WithoutDuplicates()
    {
        // Arrange (Diamond Graph: CoreLib <- ServiceA & ServiceB <- AppHost)
        using var ws = TestWorkspace.CreateWorkspace();
        await ws.InitGitRepositoryAsync();

        _ = await ws.CreateTextFileAsync("src/CoreLib/CoreLib.csproj",
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><IsPackable>true</IsPackable></PropertyGroup></Project>");

        _ = await ws.CreateTextFileAsync("src/ServiceA/ServiceA.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><IsPackable>true</IsPackable></PropertyGroup>
              <ItemGroup>
                <ProjectReference Include="../CoreLib/CoreLib.csproj" />
              </ItemGroup>
            </Project>
            """);

        _ = await ws.CreateTextFileAsync("src/ServiceB/ServiceB.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><IsPackable>true</IsPackable></PropertyGroup>
              <ItemGroup>
                <ProjectReference Include="../CoreLib/CoreLib.csproj" />
              </ItemGroup>
            </Project>
            """);

        _ = await ws.CreateTextFileAsync("src/AppHost/AppHost.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><IsPackable>true</IsPackable></PropertyGroup>
              <ItemGroup>
                <ProjectReference Include="../ServiceA/ServiceA.csproj" />
                <ProjectReference Include="../ServiceB/ServiceB.csproj" />
              </ItemGroup>
            </Project>
            """);

        var baselineVersionsXml = """
            <Project>
              <PropertyGroup>
                <CoreLibVersion>1.0.0</CoreLibVersion>
                <ServiceAVersion>1.0.0</ServiceAVersion>
                <ServiceBVersion>1.0.0</ServiceBVersion>
                <AppHostVersion>1.0.0</AppHostVersion>
              </PropertyGroup>
            </Project>
            """;

        await ws.CreateFileCommitWithTagsAsync("eng/Versions.props", baselineVersionsXml,
            "CoreLib-v1.0.0", "ServiceA-v1.0.0", "ServiceB-v1.0.0", "AppHost-v1.0.0");

        var solution = await ws.CreateSolutionAsync([
            ("CoreLib", "src/CoreLib/CoreLib.csproj"),
            ("ServiceA", "src/ServiceA/ServiceA.csproj"),
            ("ServiceB", "src/ServiceB/ServiceB.csproj"),
            ("AppHost", "src/AppHost/AppHost.csproj")
        ]);

        await ws.CreateTextFileAsync("src/CoreLib/IContract.cs", "// Updated Interface");
        await ws.CommitAllAsync("feat(CoreLib)!: update shared interfaces");

        // Act
        var activeProjects = VersionBumpProcessor.Execute(
            [.. solution.AllProjects],
            ws.RootDirectory,
            versionsPropsFile: (RelativePath)"eng/Versions.props",
            channel: ReleaseChannel.Stable,
            promoteToMajor: false,
            forceProjects: [],
            logger: Logger);

        // Assert
        Assert.Equal(4, activeProjects.Count);

        var coreCtx = activeProjects.First(p => p.Project.Name == "CoreLib");
        var serviceACtx = activeProjects.First(p => p.Project.Name == "ServiceA");
        var serviceBCtx = activeProjects.First(p => p.Project.Name == "ServiceB");
        var appHostCtx = activeProjects.First(p => p.Project.Name == "AppHost");

        Assert.Equal(VersionBumpType.Major, coreCtx.BumpType);
        Assert.Equal(VersionBumpType.Patch, serviceACtx.BumpType);
        Assert.Equal(VersionBumpType.Patch, serviceBCtx.BumpType);

        Assert.Equal(VersionBumpType.Patch, appHostCtx.BumpType);
        Assert.Equal("1.0.1", appHostCtx.CalculatedVersion);
    }

    #region Integration Tests: Central Package Management (CPM)

    [Fact]
    public async Task Execute_ShouldTriggerBump_WhenPackageInDirectoryPackagesPropsIsUpdatedAndReferencedByProject()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        await ws.InitGitRepositoryAsync();

        var csprojContent = """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><IsPackable>true</IsPackable></PropertyGroup>
              <ItemGroup>
                <PackageReference Include="Newtonsoft.Json" Version="12.0.1" />
              </ItemGroup>
            </Project>
            """;
        _ = await ws.CreateTextFileAsync("src/CoreLib/CoreLib.csproj", csprojContent);

        var baselinePackages = """
            <Project>
              <ItemGroup>
                <PackageVersion Include="Newtonsoft.Json" Version="12.0.1" />
              </ItemGroup>
            </Project>
            """;
        await ws.CreateFileCommitWithTagsAsync("Directory.Packages.props", baselinePackages, "CoreLib-v1.0.0");

        var baselineVersionsXml = """
            <Project>
              <PropertyGroup>
                <CoreLibVersion>1.0.0</CoreLibVersion>
              </PropertyGroup>
            </Project>
            """;
        await ws.CreateTextFileAsync("eng/Versions.props", baselineVersionsXml);
        await ws.CommitAllAsync("Add baseline versions");

        var solution = await ws.CreateSolutionAsync([("CoreLib", "src/CoreLib/CoreLib.csproj")]);

        // Bump Newtonsoft.Json version in Directory.Packages.props
        var updatedPackages = """
            <Project>
              <ItemGroup>
                <PackageVersion Include="Newtonsoft.Json" Version="13.0.3" />
              </ItemGroup>
            </Project>
            """;
        await ws.CreateTextFileAsync("Directory.Packages.props", updatedPackages);
        await ws.CommitAllAsync("cpm: update Newtonsoft.Json to 13.0.3");

        // Act
        var activeProjects = VersionBumpProcessor.Execute(
            [.. solution.AllProjects],
            ws.RootDirectory,
            versionsPropsFile: (RelativePath)"eng/Versions.props",
            channel: ReleaseChannel.Stable,
            promoteToMajor: false,
            forceProjects: [],
            logger: Logger);

        // Assert
        var coreCtx = Assert.Single(activeProjects);
        Assert.Equal(VersionBumpType.Patch, coreCtx.BumpType);
        Assert.Equal("1.0.1", coreCtx.CalculatedVersion);
    }

    [Fact]
    public async Task Execute_ShouldIgnoreDirectoryPackagesPropsChanges_WhenUpdatedPackageIsNotReferencedByProject()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        await ws.InitGitRepositoryAsync();

        var csprojContent = """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><IsPackable>true</IsPackable></PropertyGroup>
              <ItemGroup>
                <PackageReference Include="Serilog" Version="2.0.0" />
              </ItemGroup>
            </Project>
            """;
        _ = await ws.CreateTextFileAsync("src/CoreLib/CoreLib.csproj", csprojContent);

        var baselinePackages = """
            <Project>
              <ItemGroup>
                <PackageVersion Include="Newtonsoft.Json" Version="12.0.1" />
              </ItemGroup>
            </Project>
            """;
        await ws.CreateFileCommitWithTagsAsync("Directory.Packages.props", baselinePackages, "CoreLib-v1.0.0");

        var baselineVersionsXml = """
            <Project>
              <PropertyGroup>
                <CoreLibVersion>1.0.0</CoreLibVersion>
              </PropertyGroup>
            </Project>
            """;
        await ws.CreateTextFileAsync("eng/Versions.props", baselineVersionsXml);
        await ws.CommitAllAsync("Add baseline versions");

        var solution = await ws.CreateSolutionAsync([("CoreLib", "src/CoreLib/CoreLib.csproj")]);

        // Update Newtonsoft.Json which CoreLib does NOT reference
        var updatedPackages = """
            <Project>
              <ItemGroup>
                <PackageVersion Include="Newtonsoft.Json" Version="13.0.3" />
              </ItemGroup>
            </Project>
            """;
        await ws.CreateTextFileAsync("Directory.Packages.props", updatedPackages);
        await ws.CommitAllAsync("cpm: update Newtonsoft.Json to 13.0.3");

        // Act
        var activeProjects = VersionBumpProcessor.Execute(
            [.. solution.AllProjects],
            ws.RootDirectory,
            versionsPropsFile: (RelativePath)"eng/Versions.props",
            channel: ReleaseChannel.Stable,
            promoteToMajor: false,
            forceProjects: [],
            logger: Logger);

        // Assert: Project should be skipped since it doesn't reference the updated package
        Assert.Empty(activeProjects);
    }

    [Theory]
    [InlineData("net10.0", "10.0.17", "Multi,Net10Only")]
    [InlineData("net11.0", "11.0.2", "Multi,Net11Only")]
    public async Task Execute_ShouldBumpOnlyProjectsTargetingChangedFramework_WhenConditionalPackageVersionChanges(
        string changedTargetFramework,
        string updatedVersion,
        string expectedProjectsCsv)
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        await ws.InitGitRepositoryAsync();

        _ = await ws.CreateTextFileAsync("src/Multi/Multi.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <IsPackable>true</IsPackable>
                <TargetFrameworks>net10.0;net11.0</TargetFrameworks>
              </PropertyGroup>
              <ItemGroup>
                <PackageReference Include="Microsoft.Extensions.Options" />
              </ItemGroup>
            </Project>
            """);

        _ = await ws.CreateTextFileAsync("src/Net10Only/Net10Only.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <IsPackable>true</IsPackable>
                <TargetFramework>net10.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <PackageReference Include="Microsoft.Extensions.Options" />
              </ItemGroup>
            </Project>
            """);

        _ = await ws.CreateTextFileAsync("src/Net11Only/Net11Only.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <IsPackable>true</IsPackable>
                <TargetFramework>net11.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <PackageReference Include="Microsoft.Extensions.Options" />
              </ItemGroup>
            </Project>
            """);

        var baselinePackages = """
            <Project>
              <ItemGroup Condition="'$(TargetFramework)' == 'net10.0'">
                <PackageVersion Include="Microsoft.Extensions.Options" Version="10.0.16" />
              </ItemGroup>
              <ItemGroup Condition="'$(TargetFramework)' == 'net11.0'">
                <PackageVersion Include="Microsoft.Extensions.Options" Version="11.0.1" />
              </ItemGroup>
            </Project>
            """;
        await ws.CreateFileCommitWithTagsAsync("Directory.Packages.props", baselinePackages, "Multi-v1.0.0", "Net10Only-v1.0.0", "Net11Only-v1.0.0");

        var baselineVersionsXml = """
            <Project>
              <PropertyGroup>
                <MultiVersion>1.0.0</MultiVersion>
                <Net10OnlyVersion>1.0.0</Net10OnlyVersion>
                <Net11OnlyVersion>1.0.0</Net11OnlyVersion>
              </PropertyGroup>
            </Project>
            """;
        await ws.CreateTextFileAsync("eng/Versions.props", baselineVersionsXml);
        await ws.CommitAllAsync("Add baseline versions");

        var solution = await ws.CreateSolutionAsync(
            [("Multi", "src/Multi/Multi.csproj"), ("Net10Only", "src/Net10Only/Net10Only.csproj"), ("Net11Only", "src/Net11Only/Net11Only.csproj")]);

        var updatedPackages = baselinePackages.Replace(
            $"Version=\"{changedTargetFramework switch { "net10.0" => "10.0.16", _ => "11.0.1" }}\"",
            $"Version=\"{updatedVersion}\"",
            StringComparison.Ordinal);
        await ws.CreateTextFileAsync("Directory.Packages.props", updatedPackages);
        await ws.CommitAllAsync("cpm: update package version for one framework");

        // Act
        var activeProjects = VersionBumpProcessor.Execute(
            [.. solution.AllProjects],
            ws.RootDirectory,
            versionsPropsFile: (RelativePath)"eng/Versions.props",
            channel: ReleaseChannel.Stable,
            promoteToMajor: false,
            forceProjects: [],
            logger: Logger);

        // Assert
        var expectedProjects = expectedProjectsCsv.Split(',', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(expectedProjects.Order(StringComparer.Ordinal), activeProjects.Select(static project => project.Project.Name).Order(StringComparer.Ordinal));
        Assert.All(activeProjects, project => Assert.Equal(VersionBumpType.Patch, project.BumpType));
    }

    [Fact]
    public async Task Execute_ShouldTreatBaselineUnconditionalPackageVersionAsAllFrameworks()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        await ws.InitGitRepositoryAsync();

        _ = await ws.CreateTextFileAsync("src/Multi/Multi.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <IsPackable>true</IsPackable>
                <TargetFrameworks>net10.0;net11.0</TargetFrameworks>
              </PropertyGroup>
              <ItemGroup>
                <PackageReference Include="Microsoft.Extensions.Options" />
              </ItemGroup>
            </Project>
            """);

        _ = await ws.CreateTextFileAsync("src/Net11Only/Net11Only.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <IsPackable>true</IsPackable>
                <TargetFramework>net11.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <PackageReference Include="Microsoft.Extensions.Options" />
              </ItemGroup>
            </Project>
            """);

        var baselinePackages = """
            <Project>
              <ItemGroup>
                <PackageVersion Include="Microsoft.Extensions.Options" Version="11.0.1" />
              </ItemGroup>
            </Project>
            """;
        await ws.CreateFileCommitWithTagsAsync("Directory.Packages.props", baselinePackages, "Multi-v1.0.0", "Net11Only-v1.0.0");

        var baselineVersionsXml = """
            <Project>
              <PropertyGroup>
                <MultiVersion>1.0.0</MultiVersion>
                <Net11OnlyVersion>1.0.0</Net11OnlyVersion>
              </PropertyGroup>
            </Project>
            """;
        await ws.CreateTextFileAsync("eng/Versions.props", baselineVersionsXml);
        await ws.CommitAllAsync("Add baseline versions");

        var solution = await ws.CreateSolutionAsync([("Multi", "src/Multi/Multi.csproj"), ("Net11Only", "src/Net11Only/Net11Only.csproj")]);

        var updatedPackages = """
            <Project>
              <ItemGroup Condition="'$(TargetFramework)' == 'net10.0'">
                <PackageVersion Include="Microsoft.Extensions.Options" Version="10.0.16" />
              </ItemGroup>
              <ItemGroup Condition="'$(TargetFramework)' == 'net11.0'">
                <PackageVersion Include="Microsoft.Extensions.Options" Version="11.0.1" />
              </ItemGroup>
            </Project>
            """;
        await ws.CreateTextFileAsync("Directory.Packages.props", updatedPackages);
        await ws.CommitAllAsync("cpm: split package version by framework");

        // Act
        var activeProjects = VersionBumpProcessor.Execute(
            [.. solution.AllProjects],
            ws.RootDirectory,
            versionsPropsFile: (RelativePath)"eng/Versions.props",
            channel: ReleaseChannel.Stable,
            promoteToMajor: false,
            forceProjects: [],
            logger: Logger);

        // Assert
        var project = Assert.Single(activeProjects);
        Assert.Equal("Multi", project.Project.Name);
        Assert.Equal(VersionBumpType.Patch, project.BumpType);
    }

    #endregion

    #region Integration Tests: PublicAPI Promotion & Release Channels

    [Fact]
    public async Task Execute_ShouldPromotePublicApi_OnlyWhenChannelIsStable()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        await ws.InitGitRepositoryAsync();

        _ = await ws.CreateTextFileAsync("src/CoreLib/CoreLib.csproj",
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><IsPackable>true</IsPackable></PropertyGroup></Project>");

        var baselineVersionsXml = """
            <Project>
              <PropertyGroup>
                <CoreLibVersion>1.0.0</CoreLibVersion>
              </PropertyGroup>
            </Project>
            """;
        // Create baseline tag commit
        await ws.CreateFileCommitWithTagsAsync("eng/Versions.props", baselineVersionsXml, "CoreLib-v1.0.0");

        // Add unshipped API changes AFTER the baseline tag commit
        var unshippedContent = """
            #nullable enable
            CoreLib.ClassA.NewApiMethod() -> void
            """;
        await ws.CreateTextFileAsync("src/CoreLib/PublicAPI.Unshipped.txt", unshippedContent);
        await ws.CommitAllAsync("Add unshipped public API");

        var solution = await ws.CreateSolutionAsync([("CoreLib", "src/CoreLib/CoreLib.csproj")]);

        // Act 1: Execute for Beta channel (Pre-release)
        var betaProjects = VersionBumpProcessor.Execute(
            [.. solution.AllProjects],
            ws.RootDirectory,
            versionsPropsFile: (RelativePath)"eng/Versions.props",
            channel: ReleaseChannel.Beta,
            promoteToMajor: false,
            forceProjects: [],
            logger: Logger);

        // Assert 1: PublicAPI should NOT be promoted on Beta channel
        var shippedPath = ws.RootDirectory / "src/CoreLib/PublicAPI.Shipped.txt";
        Assert.False(File.Exists(shippedPath));
        Assert.Single(betaProjects);

        // Act 2: Execute for Stable channel
        var stableProjects = VersionBumpProcessor.Execute(
            [.. solution.AllProjects],
            ws.RootDirectory,
            versionsPropsFile: (RelativePath)"eng/Versions.props",
            channel: ReleaseChannel.Stable,
            promoteToMajor: false,
            forceProjects: [],
            logger: Logger);

        // Assert 2: PublicAPI SHOULD be promoted on Stable channel
        Assert.Single(stableProjects);
        Assert.True(File.Exists(shippedPath));
        var shippedLines = await File.ReadAllLinesAsync(shippedPath, TestContext.Current.CancellationToken);
        Assert.Contains("CoreLib.ClassA.NewApiMethod() -> void", shippedLines);
    }

    #endregion

    #region Integration Tests: Filtering & Initialization

    [Fact]
    public async Task Execute_ShouldIgnoreProjects_WithoutPackableProperties()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        await ws.InitGitRepositoryAsync();

        // Project without IsPackable or GeneratePackageOnBuild
        var internalCsproj = """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <IsPackable>false</IsPackable>
              </PropertyGroup>
            </Project>
            """;
        _ = await ws.CreateTextFileAsync("src/InternalTools/InternalTools.csproj", internalCsproj);
        await ws.CommitAllAsync("Add internal non-packable tool");

        var solution = await ws.CreateSolutionAsync([("InternalTools", "src/InternalTools/InternalTools.csproj")]);

        // Act
        var activeProjects = VersionBumpProcessor.Execute(
            [.. solution.AllProjects],
            ws.RootDirectory,
            versionsPropsFile: (RelativePath)"eng/Versions.props",
            channel: ReleaseChannel.Stable,
            promoteToMajor: false,
            forceProjects: [],
            logger: Logger);

        // Assert: Non-packable project should be ignored
        Assert.Empty(activeProjects);
    }

    [Fact]
    public async Task Execute_ShouldInitializeNewProjectAs100_WhenPromoteToMajorIsTrueAndChannelIsExplicit()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        await ws.InitGitRepositoryAsync();

        var csprojContent = """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><IsPackable>true</IsPackable></PropertyGroup>
            </Project>
            """;
        _ = await ws.CreateTextFileAsync("src/NewLib/NewLib.csproj", csprojContent);
        await ws.CommitAllAsync("Add new library");

        var solution = await ws.CreateSolutionAsync([("NewLib", "src/NewLib/NewLib.csproj")]);

        // Act
        var activeProjects = VersionBumpProcessor.Execute(
            [.. solution.AllProjects],
            ws.RootDirectory,
            versionsPropsFile: (RelativePath)"eng/Versions.props",
            channel: ReleaseChannel.Stable,
            promoteToMajor: true,
            forceProjects: [],
            logger: Logger);

        // Assert: Initial version should be 1.0.0 instead of default 0.1.0
        var ctx = Assert.Single(activeProjects);
        Assert.True(ctx.IsNewProject);
        Assert.Equal("1.0.0", ctx.CalculatedVersion);
    }

    #endregion

    #region Integration Tests: Analyzer Releases Promotion & Bump

    [Fact]
    public async Task Execute_ShouldPromoteAnalyzerReleases_OnlyWhenChannelIsStable()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        await ws.InitGitRepositoryAsync();

        _ = await ws.CreateTextFileAsync("src/CoreLib/CoreLib.csproj",
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><IsPackable>true</IsPackable></PropertyGroup></Project>");

        var baselineVersionsXml = """
            <Project>
              <PropertyGroup>
                <CoreLibVersion>1.0.0</CoreLibVersion>
              </PropertyGroup>
            </Project>
            """;
        await ws.CreateFileCommitWithTagsAsync("eng/Versions.props", baselineVersionsXml, "CoreLib-v1.0.0");

        var unshippedContent = """
            ; Unshipped analyzer release

            ### New Rules

            Rule ID | Category | Severity | Notes
            --------|----------|----------|-------
            FILIN101 | Usage | Warning | MissingPartialModifier
            """;
        _ = await ws.CreateTextFileAsync("src/CoreLib/AnalyzerReleases.Unshipped.md", unshippedContent);
        await ws.CommitAllAsync("chore: add analyzer rule");

        var solution = await ws.CreateSolutionAsync([("CoreLib", "src/CoreLib/CoreLib.csproj")]);

        // Act 1: Execute for Beta channel (Pre-release)
        var betaProjects = VersionBumpProcessor.Execute(
            [.. solution.AllProjects],
            ws.RootDirectory,
            versionsPropsFile: (RelativePath)"eng/Versions.props",
            channel: ReleaseChannel.Beta,
            promoteToMajor: false,
            forceProjects: [],
            logger: Logger);

        // Assert 1: Analyzer releases should NOT be promoted on Beta channel
        var shippedPath = ws.RootDirectory / "src/CoreLib/AnalyzerReleases.Shipped.md";
        Assert.False(File.Exists(shippedPath));
        var betaProject = Assert.Single(betaProjects);
        Assert.Equal(VersionBumpType.Minor, betaProject.BumpType);

        // Act 2: Execute for Stable channel
        var stableProjects = VersionBumpProcessor.Execute(
            [.. solution.AllProjects],
            ws.RootDirectory,
            versionsPropsFile: (RelativePath)"eng/Versions.props",
            channel: ReleaseChannel.Stable,
            promoteToMajor: false,
            forceProjects: [],
            logger: Logger);

        // Assert 2: Analyzer releases SHOULD be promoted on Stable channel
        var stableProject = Assert.Single(stableProjects);
        Assert.True(File.Exists(shippedPath));
        var shippedLines = await File.ReadAllLinesAsync(shippedPath, TestContext.Current.CancellationToken);
        Assert.Contains($"## Release {stableProject.CalculatedVersion}", shippedLines);
        Assert.Contains("FILIN101 | Usage | Warning | MissingPartialModifier", shippedLines);

        var unshippedLines = await File.ReadAllLinesAsync(
            ws.RootDirectory / "src/CoreLib/AnalyzerReleases.Unshipped.md",
            TestContext.Current.CancellationToken);
        Assert.DoesNotContain(unshippedLines, line => line.Contains("FILIN101", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Execute_ShouldBumpPackage_AndPromoteAnalyzerReleases_WhenOnlyGeneratorFilesChange()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        await ws.InitGitRepositoryAsync();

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
        _ = await ws.CreateTextFileAsync("src/Filin.Abstractions/src/Filin.Abstractions.csproj", packageProject);
        _ = await ws.CreateTextFileAsync("src/Filin.Abstractions/gen/Filin.Generators/Filin.Generators.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\" />");
        _ = await ws.CreateTextFileAsync(
            "src/Filin.Abstractions/gen/Filin.Generators/AnalyzerReleases.Shipped.md",
            "; Shipped analyzer releases\n");
        _ = await ws.CreateTextFileAsync(
            "src/Filin.Abstractions/gen/Filin.Generators/AnalyzerReleases.Unshipped.md",
            "; Unshipped analyzer release\n");

        var baselineVersionsXml = """
            <Project>
              <PropertyGroup>
                <FilinAbstractionsVersion>1.0.0</FilinAbstractionsVersion>
              </PropertyGroup>
            </Project>
            """;
        await ws.CreateFileCommitWithTagsAsync("eng/Versions.props", baselineVersionsXml, "Filin.Abstractions-v1.0.0");

        var unshippedContent = """
            ; Unshipped analyzer release

            ### New Rules

            Rule ID | Category | Severity | Notes
            --------|----------|----------|-------
            FILIN201 | Usage | Warning | MissingDeciderAttribute
            """;
        _ = await ws.CreateTextFileAsync(
            "src/Filin.Abstractions/gen/Filin.Generators/AnalyzerReleases.Unshipped.md",
            unshippedContent);
        await ws.CommitAllAsync("chore: add analyzer rule");

        var solution = await ws.CreateSolutionAsync([("Filin.Abstractions", "src/Filin.Abstractions/src/Filin.Abstractions.csproj")]);

        // Act
        var activeProjects = VersionBumpProcessor.Execute(
            [.. solution.AllProjects],
            ws.RootDirectory,
            versionsPropsFile: (RelativePath)"eng/Versions.props",
            channel: ReleaseChannel.Stable,
            promoteToMajor: false,
            forceProjects: [],
            logger: Logger);

        // Assert
        var project = Assert.Single(activeProjects);
        Assert.Equal(VersionBumpType.Minor, project.BumpType);
        Assert.Equal("1.1.0", project.CalculatedVersion);

        var shippedText = await File.ReadAllTextAsync(
            ws.RootDirectory / "src/Filin.Abstractions/gen/Filin.Generators/AnalyzerReleases.Shipped.md",
            TestContext.Current.CancellationToken);
        Assert.Contains("## Release 1.1.0", shippedText, StringComparison.Ordinal);
        Assert.Contains("FILIN201 | Usage | Warning | MissingDeciderAttribute", shippedText, StringComparison.Ordinal);

        var unshippedLines = await File.ReadAllLinesAsync(
            ws.RootDirectory / "src/Filin.Abstractions/gen/Filin.Generators/AnalyzerReleases.Unshipped.md",
            TestContext.Current.CancellationToken);
        Assert.DoesNotContain(unshippedLines, line => line.Contains("FILIN201", StringComparison.Ordinal));
    }

    #endregion

    [Fact]
    public async Task ExecuteWithResult_ShouldIncludeFinalVersionsForSkippedPackableProjects()
    {
        // Arrange
        using var ws = TestWorkspace.CreateWorkspace();
        await ws.InitGitRepositoryAsync();

        _ = await ws.CreateTextFileAsync("src/CoreLib/CoreLib.csproj",
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><IsPackable>true</IsPackable></PropertyGroup></Project>");
        _ = await ws.CreateTextFileAsync("src/OtherLib/OtherLib.csproj",
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><IsPackable>true</IsPackable></PropertyGroup></Project>");

        var baselineVersionsXml = """
            <Project>
              <PropertyGroup>
                <CoreLibVersion>1.0.0</CoreLibVersion>
                <OtherLibVersion>5.0.0</OtherLibVersion>
              </PropertyGroup>
            </Project>
            """;
        await ws.CreateFileCommitWithTagsAsync(
            "eng/Versions.props",
            baselineVersionsXml,
            "CoreLib-v1.0.0",
            "OtherLib-v5.0.0");

        var solution = await ws.CreateSolutionAsync([
            ("CoreLib", "src/CoreLib/CoreLib.csproj"),
            ("OtherLib", "src/OtherLib/OtherLib.csproj")
        ]);

        await ws.CreateTextFileAsync("src/CoreLib/Class1.cs", "// Breaking API change");
        await ws.CommitAllAsync("feat(CoreLib)!: breaking change");

        // Act
        var result = VersionBumpProcessor.ExecuteWithResult(
            [.. solution.AllProjects],
            ws.RootDirectory,
            versionsPropsFile: (RelativePath)"eng/Versions.props",
            channel: ReleaseChannel.Stable,
            promoteToMajor: false,
            forceProjects: [],
            logger: Logger);

        // Assert
        var packedProject = Assert.Single(result.ProjectsToPack);
        Assert.Equal("CoreLib", packedProject.Project.Name);
        Assert.Equal("2.0.0", packedProject.FinalVersion);

        Assert.Equal(2, result.PackableProjects.Count);
        var otherProject = result.PackableProjects.Single(project => project.Project.Name == "OtherLib");
        Assert.Equal("5.0.0", otherProject.FinalVersion);
        Assert.DoesNotContain(result.ProjectsToPack, project => project.Project.Name == "OtherLib");
    }
}
