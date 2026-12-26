using System.Collections.Immutable;

using NuGet.Packaging;
using NuGet.Versioning;

namespace Release.Automation;

sealed record PackageValidationError(
    string PackageId,
    string PackageVersion,
    string? TargetFramework,
    string? DependencyId,
    string Actual,
    string Expected)
{
    public string FormatMessage()
    {
        if (DependencyId is null)
        {
            return $"{PackageId} {PackageVersion}: package version is {Actual}, expected {Expected}";
        }

        var frameworkSuffix = string.IsNullOrEmpty(TargetFramework) ? string.Empty : $" ({TargetFramework})";

        return $"{PackageId} {PackageVersion}: dependency {DependencyId}{frameworkSuffix} has version range {Actual}, expected {Expected}";
    }
}

static class PackageDependencyValidator
{
    public static ImmutableList<PackageValidationError> Validate(
        IReadOnlyCollection<string> packagePaths,
        IReadOnlyDictionary<string, string> expectedVersionsByPackageId)
    {
        ArgumentNullException.ThrowIfNull(packagePaths);
        ArgumentNullException.ThrowIfNull(expectedVersionsByPackageId);

        var expectedVersions = expectedVersionsByPackageId.ToDictionary(
            pair => pair.Key,
            pair => NuGetVersion.Parse(pair.Value),
            StringComparer.OrdinalIgnoreCase);

        var errors = ImmutableList.CreateBuilder<PackageValidationError>();

        foreach (var packagePath in packagePaths.Order(StringComparer.Ordinal))
        {
            ValidatePackage(packagePath, expectedVersions, errors);
        }

        return errors.ToImmutable();
    }

    static void ValidatePackage(
        string packagePath,
        Dictionary<string, NuGetVersion> expectedVersions,
        ImmutableList<PackageValidationError>.Builder errors)
    {
        using var reader = new PackageArchiveReader(packagePath);
        var nuspec = reader.NuspecReader;
        var packageId = nuspec.GetId();
        var packageVersion = nuspec.GetVersion();

        if (expectedVersions.TryGetValue(packageId, out var expectedPackageVersion)
            && !packageVersion.Equals(expectedPackageVersion))
        {
            errors.Add(new PackageValidationError(
                packageId,
                packageVersion.ToFullString(),
                TargetFramework: null,
                DependencyId: null,
                Actual: packageVersion.ToFullString(),
                Expected: expectedPackageVersion.ToFullString()));
        }

        foreach (var group in nuspec.GetDependencyGroups())
        {
            var targetFramework = group.TargetFramework?.GetShortFolderName();

            foreach (var dependency in group.Packages)
            {
                if (!expectedVersions.TryGetValue(dependency.Id, out var expectedVersion))
                {
                    continue;
                }

                if (IsExpectedMinimumRange(dependency.VersionRange, expectedVersion))
                {
                    continue;
                }

                errors.Add(new PackageValidationError(
                    packageId,
                    packageVersion.ToFullString(),
                    targetFramework,
                    dependency.Id,
                    dependency.VersionRange?.ToString() ?? "(any)",
                    $">= {expectedVersion.ToFullString()}"));
            }
        }
    }

    static bool IsExpectedMinimumRange(VersionRange? actual, NuGetVersion expectedVersion) =>
        actual is not null
        && actual.MinVersion is not null
        && actual.MinVersion.Equals(expectedVersion)
        && actual.IsMinInclusive
        && actual.MaxVersion is null;
}
