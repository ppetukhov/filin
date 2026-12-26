using System.IO.Compression;
using System.Xml.Linq;

namespace Release.Automation.Tests;

public class PackageDependencyValidatorTests
{
    static readonly XNamespace NuspecNamespace = "http://schemas.microsoft.com/packaging/2013/05/nuspec.xsd";

    [Fact]
    public void Validate_WhenProjectDependencyHasExpectedMinimumVersion_ReturnsNoErrors()
    {
        using var directory = new TemporaryDirectory();
        var packagePath = CreatePackage(
            directory.Path,
            "Filin",
            "0.3.0",
            ("Filin.Abstractions", "0.5.0", "net10.0"));

        var errors = PackageDependencyValidator.Validate(
            [packagePath],
            ExpectedVersions(
                ("Filin", "0.3.0"),
                ("Filin.Abstractions", "0.5.0")));

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_WhenProjectDependencyUsesParentVersion_ReturnsError()
    {
        using var directory = new TemporaryDirectory();
        var packagePath = CreatePackage(
            directory.Path,
            "Filin",
            "0.3.0",
            ("Filin.Abstractions", "0.3.0", "net10.0"));

        var errors = PackageDependencyValidator.Validate(
            [packagePath],
            ExpectedVersions(
                ("Filin", "0.3.0"),
                ("Filin.Abstractions", "0.5.0")));

        var error = Assert.Single(errors);
        Assert.Equal("Filin", error.PackageId);
        Assert.Equal("Filin.Abstractions", error.DependencyId);
        Assert.Equal("net10.0", error.TargetFramework);
        Assert.Contains("0.3.0", error.Actual, StringComparison.Ordinal);
        Assert.Equal(">= 0.5.0", error.Expected);

        var message = error.FormatMessage();
        Assert.Contains("Filin 0.3.0", message, StringComparison.Ordinal);
        Assert.Contains("Filin.Abstractions", message, StringComparison.Ordinal);
        Assert.Contains("expected >= 0.5.0", message, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_IgnoresExternalDependencies()
    {
        using var directory = new TemporaryDirectory();
        var packagePath = CreatePackage(
            directory.Path,
            "Filin",
            "0.3.0",
            ("Microsoft.Extensions.Logging", "11.0.1", "net10.0"));

        var errors = PackageDependencyValidator.Validate(
            [packagePath],
            ExpectedVersions(("Filin", "0.3.0")));

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_HandlesPrereleaseVersions()
    {
        using var directory = new TemporaryDirectory();
        var packagePath = CreatePackage(
            directory.Path,
            "Filin",
            "0.3.0-alpha.5",
            ("Filin.Abstractions", "0.5.0-beta.1", "net10.0"));

        var errors = PackageDependencyValidator.Validate(
            [packagePath],
            ExpectedVersions(
                ("Filin", "0.3.0-alpha.5"),
                ("Filin.Abstractions", "0.5.0-beta.1")));

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_WhenPackageVersionDiffers_ReturnsError()
    {
        using var directory = new TemporaryDirectory();
        var packagePath = CreatePackage(directory.Path, "Filin", "0.3.0");

        var errors = PackageDependencyValidator.Validate(
            [packagePath],
            ExpectedVersions(("Filin", "0.4.0")));

        var error = Assert.Single(errors);
        Assert.Equal("Filin", error.PackageId);
        Assert.Null(error.DependencyId);
        Assert.Equal("0.3.0", error.Actual);
        Assert.Equal("0.4.0", error.Expected);
        Assert.Contains("package version is 0.3.0, expected 0.4.0", error.FormatMessage(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("(0.5.0, )")]
    [InlineData("[0.4.0, )")]
    [InlineData("[0.5.0, 0.6.0)")]
    [InlineData("[0.5.0]")]
    public void Validate_WhenDependencyRangeIsNotExpectedMinimum_ReturnsError(string versionRange)
    {
        using var directory = new TemporaryDirectory();
        var packagePath = CreatePackage(
            directory.Path,
            "Filin",
            "0.3.0",
            ("Filin.Abstractions", versionRange, "net10.0"));

        var errors = PackageDependencyValidator.Validate(
            [packagePath],
            ExpectedVersions(
                ("Filin", "0.3.0"),
                ("Filin.Abstractions", "0.5.0")));

        var error = Assert.Single(errors);
        Assert.Equal("Filin.Abstractions", error.DependencyId);
        Assert.Equal(">= 0.5.0", error.Expected);
    }

    [Fact]
    public void Validate_ReportsErrorsAcrossAllPackages()
    {
        using var directory = new TemporaryDirectory();
        var filinPackage = CreatePackage(
            directory.Path,
            "Filin",
            "0.3.0",
            ("Filin.Abstractions", "0.3.0", "net10.0"));
        var projectionPackage = CreatePackage(
            directory.Path,
            "Filin.ProjectionStore.AdoNet",
            "0.2.0",
            ("Filin.Abstractions", "0.2.0", "net10.0"));

        var errors = PackageDependencyValidator.Validate(
            [filinPackage, projectionPackage],
            ExpectedVersions(
                ("Filin", "0.3.0"),
                ("Filin.ProjectionStore.AdoNet", "0.2.0"),
                ("Filin.Abstractions", "0.5.0")));

        Assert.Equal(2, errors.Count);
        Assert.Contains(errors, error => error.PackageId == "Filin");
        Assert.Contains(errors, error => error.PackageId == "Filin.ProjectionStore.AdoNet");
    }

    static Dictionary<string, string> ExpectedVersions(params (string PackageId, string Version)[] versions) =>
        versions.ToDictionary(
            version => version.PackageId,
            version => version.Version,
            StringComparer.OrdinalIgnoreCase);

    static string CreatePackage(
        string directory,
        string id,
        string version,
        params (string Id, string VersionRange, string TargetFramework)[] dependencies)
    {
        var packagePath = Path.Combine(directory, $"{id}.{version}.nupkg");
        var nuspec = new XDocument(
            new XDeclaration("1.0", "utf-8", null),
            new XElement(
                NuspecNamespace + "package",
                new XElement(
                    NuspecNamespace + "metadata",
                    new XElement(NuspecNamespace + "id", id),
                    new XElement(NuspecNamespace + "version", version),
                    new XElement(NuspecNamespace + "authors", "Filin Tests"),
                    new XElement(NuspecNamespace + "description", "Test package"),
                    new XElement(
                        NuspecNamespace + "dependencies",
                        dependencies.Select(dependency =>
                            new XElement(
                                NuspecNamespace + "group",
                                new XAttribute("targetFramework", dependency.TargetFramework),
                                new XElement(
                                    NuspecNamespace + "dependency",
                                    new XAttribute("id", dependency.Id),
                                    new XAttribute("version", dependency.VersionRange))))))));

        using var archive = ZipFile.Open(packagePath, ZipArchiveMode.Create);
        var entry = archive.CreateEntry($"{id}.nuspec");

        using var stream = entry.Open();
        nuspec.Save(stream);

        return packagePath;
    }

    sealed class TemporaryDirectory : IDisposable
    {
        public TemporaryDirectory()
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"filin-release-tests-{Guid.NewGuid():N}");
            _ = Directory.CreateDirectory(Path);
        }

        public string Path { get; }

        public void Dispose() => Directory.Delete(Path, recursive: true);
    }
}
