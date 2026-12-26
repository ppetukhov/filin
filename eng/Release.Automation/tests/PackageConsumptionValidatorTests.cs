using System.Xml.Linq;

namespace Release.Automation.Tests;

public class PackageConsumptionValidatorTests
{
    [Fact]
    public void CreateProjectFile_IncludesAllPackagesForBothTargetFrameworks()
    {
        var content = PackageConsumptionValidator.CreateProjectFile(
        [
            new ConsumerPackage("Filin", "0.3.0"),
            new ConsumerPackage("Filin.Abstractions", "0.5.0")
        ]);

        var document = XDocument.Parse(content);
        var project = Assert.IsType<XElement>(document.Root);
        Assert.Equal("Project", project.Name.LocalName);

        var properties = project.Element("PropertyGroup");
        Assert.NotNull(properties);
        Assert.Equal("net10.0;net11.0", properties.Element("TargetFrameworks")?.Value);
        Assert.Equal("true", properties.Element("TreatWarningsAsErrors")?.Value);
        Assert.Equal("CS8032", properties.Element("WarningsAsErrors")?.Value);

        var references = project
            .Element("ItemGroup")?
            .Elements("PackageReference")
            .ToDictionary(
                static element => element.Attribute("Include")?.Value ?? string.Empty,
                static element => element.Attribute("Version")?.Value ?? string.Empty,
                StringComparer.OrdinalIgnoreCase);

        Assert.NotNull(references);
        Assert.Equal(2, references.Count);
        Assert.Equal("0.5.0", references["Filin.Abstractions"]);
        Assert.Equal("0.3.0", references["Filin"]);
    }

    [Fact]
    public void CreateNuGetConfig_UsesArtifactsDirectoryAndNuGetOrg()
    {
        var artifactsDirectory = Path.Combine(Path.GetTempPath(), $"filin-package-consumption-tests-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(artifactsDirectory);

        try
        {
            var globalPackagesDirectory = Path.Combine(artifactsDirectory, "packages");
            var content = PackageConsumptionValidator.CreateNuGetConfig(artifactsDirectory, globalPackagesDirectory);

            var document = XDocument.Parse(content);
            var sources = document
                .Root?
                .Element("packageSources")?
                .Elements("add")
                .ToDictionary(
                    static element => element.Attribute("key")?.Value ?? string.Empty,
                    static element => element.Attribute("value")?.Value ?? string.Empty,
                    StringComparer.OrdinalIgnoreCase);

            Assert.NotNull(sources);
            Assert.Contains(sources, static pair => pair.Key == "nuget.org" && pair.Value == "https://api.nuget.org/v3/index.json");
            Assert.Contains(sources, pair => pair.Key == "filin-artifacts" && Path.GetFullPath(pair.Value) == Path.GetFullPath(artifactsDirectory));
            Assert.Equal(
                Path.GetFullPath(globalPackagesDirectory),
                document.Root?.Element("config")?.Element("add")?.Attribute("value")?.Value);
        }
        finally
        {
            Directory.Delete(artifactsDirectory, recursive: true);
        }
    }
}
