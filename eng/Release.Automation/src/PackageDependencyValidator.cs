using System.Collections.Immutable;

using NuGet.Packaging;
using NuGet.Versioning;

namespace Release.Automation;

enum PackageValidationErrorKind
{
    PackageVersion,
    DependencyVersion,
    MissingTargetFrameworkGroup,
    MissingTargetFrameworkAsset,
    MissingReadmeMetadata,
    MissingReadmeFile
}

sealed record PackageValidationError(
    string PackageId,
    string PackageVersion,
    string? TargetFramework,
    string? DependencyId,
    string Actual,
    string Expected,
    PackageValidationErrorKind Kind = PackageValidationErrorKind.PackageVersion)
{
    public string FormatMessage()
    {
        return Kind switch
        {
            PackageValidationErrorKind.PackageVersion =>
                $"{PackageId} {PackageVersion}: package version is {Actual}, expected {Expected}",
            PackageValidationErrorKind.DependencyVersion => FormatDependencyMessage(),
            PackageValidationErrorKind.MissingTargetFrameworkGroup =>
                $"{PackageId} {PackageVersion}: missing dependency group for target framework {TargetFramework}",
            PackageValidationErrorKind.MissingTargetFrameworkAsset =>
                $"{PackageId} {PackageVersion}: missing lib/{TargetFramework} assembly assets",
            PackageValidationErrorKind.MissingReadmeMetadata =>
                $"{PackageId} {PackageVersion}: missing readme metadata",
            PackageValidationErrorKind.MissingReadmeFile =>
                $"{PackageId} {PackageVersion}: missing README file '{Actual}'",
            _ => throw new InvalidOperationException($"Unsupported validation error kind '{Kind}'.")
        };
    }

    string FormatDependencyMessage()
    {
        var frameworkSuffix = string.IsNullOrEmpty(TargetFramework) ? string.Empty : $" ({TargetFramework})";

        return $"{PackageId} {PackageVersion}: dependency {DependencyId}{frameworkSuffix} has version range {Actual}, expected {Expected}";
    }
}

static class PackageDependencyValidator
{
    public static ImmutableList<PackageValidationError> Validate(
        IReadOnlyCollection<string> packagePaths,
        IReadOnlyDictionary<string, string> expectedVersionsByPackageId) =>
        Validate(packagePaths, expectedVersionsByPackageId, null, null);

    public static ImmutableList<PackageValidationError> Validate(
        IReadOnlyCollection<string> packagePaths,
        IReadOnlyDictionary<string, string> expectedVersionsByPackageId,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>? expectedDependencyVersionsByTargetFramework,
        IReadOnlyDictionary<string, IReadOnlyCollection<string>>? expectedTargetFrameworksByPackageId)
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
            ValidatePackage(
                packagePath,
                expectedVersions,
                expectedDependencyVersionsByTargetFramework,
                expectedTargetFrameworksByPackageId,
                errors);
        }

        return errors.ToImmutable();
    }

    static void ValidatePackage(
        string packagePath,
        Dictionary<string, NuGetVersion> expectedVersions,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>? expectedDependencyVersionsByTargetFramework,
        IReadOnlyDictionary<string, IReadOnlyCollection<string>>? expectedTargetFrameworksByPackageId,
        ImmutableList<PackageValidationError>.Builder errors)
    {
        using var reader = new PackageArchiveReader(packagePath);
        var nuspec = reader.NuspecReader;
        var packageId = nuspec.GetId();
        var packageVersion = nuspec.GetVersion();
        var dependencyGroups = nuspec.GetDependencyGroups().ToImmutableList();

        ValidateReadme(reader, packageId, packageVersion, nuspec.GetReadme(), errors);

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

        if (expectedTargetFrameworksByPackageId is not null
            && expectedTargetFrameworksByPackageId.TryGetValue(packageId, out var expectedTargetFrameworks))
        {
            ValidateExpectedTargetFrameworks(reader, packageId, packageVersion, dependencyGroups, expectedTargetFrameworks, errors);
        }

        foreach (var group in dependencyGroups)
        {
            var targetFramework = group.TargetFramework?.GetShortFolderName();

            foreach (var dependency in group.Packages)
            {
                var expectedVersion = ResolveExpectedDependencyVersion(
                    dependency.Id,
                    targetFramework,
                    expectedVersions,
                    expectedDependencyVersionsByTargetFramework);

                if (expectedVersion is null || IsExpectedMinimumRange(dependency.VersionRange, expectedVersion))
                {
                    continue;
                }

                errors.Add(new PackageValidationError(
                    packageId,
                    packageVersion.ToFullString(),
                    targetFramework,
                    dependency.Id,
                    dependency.VersionRange?.ToString() ?? "(any)",
                    $">= {expectedVersion.ToFullString()}",
                    PackageValidationErrorKind.DependencyVersion));
            }
        }
    }

    static void ValidateReadme(
        PackageArchiveReader reader,
        string packageId,
        NuGetVersion packageVersion,
        string? readmePath,
        ImmutableList<PackageValidationError>.Builder errors)
    {
        if (string.IsNullOrWhiteSpace(readmePath))
        {
            errors.Add(new PackageValidationError(
                packageId,
                packageVersion.ToFullString(),
                TargetFramework: null,
                DependencyId: null,
                Actual: "(missing)",
                Expected: "readme metadata",
                PackageValidationErrorKind.MissingReadmeMetadata));

            return;
        }

        var normalizedReadmePath = readmePath.Replace('\\', '/');
        var hasReadmeFile = reader.GetFiles().Any(file =>
            string.Equals(file.Replace('\\', '/'), normalizedReadmePath, StringComparison.OrdinalIgnoreCase));

        if (!hasReadmeFile)
        {
            errors.Add(new PackageValidationError(
                packageId,
                packageVersion.ToFullString(),
                TargetFramework: null,
                DependencyId: null,
                Actual: readmePath,
                Expected: readmePath,
                PackageValidationErrorKind.MissingReadmeFile));
        }
    }

    static void ValidateExpectedTargetFrameworks(
        PackageArchiveReader reader,
        string packageId,
        NuGetVersion packageVersion,
        ImmutableList<PackageDependencyGroup> dependencyGroups,
        IReadOnlyCollection<string> expectedTargetFrameworks,
        ImmutableList<PackageValidationError>.Builder errors)
    {
        var files = reader.GetFiles().ToImmutableList();

        foreach (var targetFramework in expectedTargetFrameworks.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var hasDependencyGroup = dependencyGroups.Any(group =>
                string.Equals(group.TargetFramework?.GetShortFolderName(), targetFramework, StringComparison.OrdinalIgnoreCase));

            if (!hasDependencyGroup)
            {
                errors.Add(new PackageValidationError(
                    packageId,
                    packageVersion.ToFullString(),
                    targetFramework,
                    DependencyId: null,
                    Actual: "(missing)",
                    Expected: targetFramework,
                    PackageValidationErrorKind.MissingTargetFrameworkGroup));
            }

            var libPrefix = $"lib/{targetFramework}/";
            var hasAssembly = files.Any(file => file.StartsWith(libPrefix, StringComparison.OrdinalIgnoreCase));

            if (!hasAssembly)
            {
                errors.Add(new PackageValidationError(
                    packageId,
                    packageVersion.ToFullString(),
                    targetFramework,
                    DependencyId: null,
                    Actual: "(missing)",
                    Expected: libPrefix,
                    PackageValidationErrorKind.MissingTargetFrameworkAsset));
            }
        }
    }

    static NuGetVersion? ResolveExpectedDependencyVersion(
        string dependencyId,
        string? targetFramework,
        Dictionary<string, NuGetVersion> expectedVersions,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>? expectedDependencyVersionsByTargetFramework)
    {
        if (expectedVersions.TryGetValue(dependencyId, out var expectedVersion))
        {
            return expectedVersion;
        }

        if (targetFramework is null
            || expectedDependencyVersionsByTargetFramework is null
            || !expectedDependencyVersionsByTargetFramework.TryGetValue(targetFramework, out var versionsForTargetFramework)
            || !versionsForTargetFramework.TryGetValue(dependencyId, out var versionString))
        {
            return null;
        }

        return NuGetVersion.Parse(versionString);
    }

    static bool IsExpectedMinimumRange(VersionRange? actual, NuGetVersion expectedVersion) =>
        actual is not null
        && actual.MinVersion is not null
        && actual.MinVersion.Equals(expectedVersion)
        && actual.IsMinInclusive
        && actual.MaxVersion is null;
}
