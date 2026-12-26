using System.Collections.Immutable;
using System.Diagnostics;
using System.Xml.Linq;

using NuGet.Packaging;
using NuGet.Versioning;

namespace Release.Automation;

sealed record ConsumerPackage(string Id, string Version);

static class PackageConsumptionValidator
{
    const string DotNetExecutable = "dotnet";
    static readonly TimeSpan ProcessTimeout = TimeSpan.FromMinutes(5);

    public static void Validate(
        string artifactsDirectory,
        IReadOnlyDictionary<string, string> expectedVersionsByPackageId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(artifactsDirectory);
        ArgumentNullException.ThrowIfNull(expectedVersionsByPackageId);

        var packages = FindPackedPackages(artifactsDirectory, expectedVersionsByPackageId);

        if (packages.IsEmpty)
        {
            return;
        }

        var consumerDirectory = Path.Combine(
            Path.GetTempPath(),
            $"filin-package-consumer-{Guid.NewGuid():N}");

        Directory.CreateDirectory(consumerDirectory);

        try
        {
            var projectPath = Path.Combine(consumerDirectory, "Consumer.csproj");

            File.WriteAllText(projectPath, CreateProjectFile(packages));
            File.WriteAllText(
                Path.Combine(consumerDirectory, "NuGet.Config"),
                CreateNuGetConfig(artifactsDirectory, Path.Combine(consumerDirectory, "packages")));
            File.WriteAllText(Path.Combine(consumerDirectory, "Consumer.cs"), "namespace Smoke { public sealed class Marker { } }");

            RunDotNet(consumerDirectory, "restore", projectPath, "--nologo");
            RunDotNet(consumerDirectory, "build", projectPath, "-c", "Release", "--no-restore", "--nologo");
        }
        finally
        {
            TryDeleteDirectory(consumerDirectory);
        }
    }

    internal static ImmutableList<ConsumerPackage> FindPackedPackages(
        string artifactsDirectory,
        IReadOnlyDictionary<string, string> expectedVersionsByPackageId)
    {
        var packages = ImmutableList.CreateBuilder<ConsumerPackage>();

        foreach (var packagePath in Directory
                     .EnumerateFiles(artifactsDirectory, "*.nupkg", SearchOption.TopDirectoryOnly)
                     .Order(StringComparer.Ordinal))
        {
            using var reader = new PackageArchiveReader(packagePath);
            var nuspec = reader.NuspecReader;
            var packageId = nuspec.GetId();
            var packageVersion = nuspec.GetVersion();

            if (!expectedVersionsByPackageId.TryGetValue(packageId, out var expectedVersionText)
                || !NuGetVersion.TryParse(expectedVersionText, out var expectedVersion)
                || !packageVersion.Equals(expectedVersion))
            {
                continue;
            }

            packages.Add(new ConsumerPackage(packageId, packageVersion.ToNormalizedString()));
        }

        return packages.ToImmutable();
    }

    internal static string CreateProjectFile(IReadOnlyCollection<ConsumerPackage> packages)
    {
        ArgumentNullException.ThrowIfNull(packages);

        var packageReferences = packages
            .OrderBy(static package => package.Id, StringComparer.OrdinalIgnoreCase)
            .Select(static package => new XElement(
                "PackageReference",
                new XAttribute("Include", package.Id),
                new XAttribute("Version", package.Version)));

        var project = new XElement(
            "Project",
            new XAttribute("Sdk", "Microsoft.NET.Sdk"),
            new XElement(
                "PropertyGroup",
                new XElement("TargetFrameworks", "net10.0;net11.0"),
                new XElement("ImplicitUsings", "enable"),
                new XElement("Nullable", "enable"),
                new XElement("TreatWarningsAsErrors", "true"),
                new XElement("WarningsAsErrors", "CS8032")),
            new XElement("ItemGroup", packageReferences));

        return project.ToString(SaveOptions.None);
    }

    internal static string CreateNuGetConfig(string artifactsDirectory, string globalPackagesDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(artifactsDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(globalPackagesDirectory);

        var config = new XElement(
            "configuration",
            new XElement(
                "config",
                new XElement(
                    "add",
                    new XAttribute("key", "globalPackagesFolder"),
                    new XAttribute("value", Path.GetFullPath(globalPackagesDirectory)))),
            new XElement(
                "packageSources",
                new XElement("clear"),
                new XElement(
                    "add",
                    new XAttribute("key", "filin-artifacts"),
                    new XAttribute("value", Path.GetFullPath(artifactsDirectory))),
                new XElement(
                    "add",
                    new XAttribute("key", "nuget.org"),
                    new XAttribute("value", "https://api.nuget.org/v3/index.json"))),
            new XElement(
                "packageSourceMapping",
                new XElement("clear"),
                new XElement(
                    "packageSource",
                    new XAttribute("key", "filin-artifacts"),
                    new XElement("package", new XAttribute("pattern", "Filin*"))),
                new XElement(
                    "packageSource",
                    new XAttribute("key", "nuget.org"),
                    new XElement("package", new XAttribute("pattern", "Filin*")),
                    new XElement("package", new XAttribute("pattern", "*")))));

        return config.ToString(SaveOptions.None);
    }

    static void RunDotNet(string workingDirectory, params string[] arguments)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = DotNetExecutable,
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        startInfo.Environment["NUGET_PACKAGES"] = Path.Combine(workingDirectory, "packages");

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException($"Failed to start '{DotNetExecutable}'.");

        var outputTask = process.StandardOutput.ReadToEndAsync();
        var errorTask = process.StandardError.ReadToEndAsync();

        if (!process.WaitForExit(ProcessTimeout))
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException($"'dotnet {string.Join(' ', arguments)}' timed out after {ProcessTimeout}.");
        }

        var output = outputTask.GetAwaiter().GetResult();
        var error = errorTask.GetAwaiter().GetResult();

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"Consumer smoke test failed: 'dotnet {string.Join(' ', arguments)}' exited with code {process.ExitCode}."
                + Environment.NewLine
                + output
                + Environment.NewLine
                + error);
        }
    }

    static void TryDeleteDirectory(string path)
    {
        try
        {
            Directory.Delete(path, recursive: true);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
