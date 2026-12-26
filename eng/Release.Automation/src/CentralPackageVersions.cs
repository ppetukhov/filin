using System.Collections.Immutable;
using System.Xml.Linq;

using Nuke.Common.IO;

namespace Release.Automation;

/// <summary>
/// Represents centrally managed package versions with optional target framework conditions.
/// </summary>
sealed class CentralPackageVersions
{
    readonly ImmutableDictionary<string, ImmutableArray<PackageVersionEntry>> _entries;

    CentralPackageVersions(ImmutableDictionary<string, ImmutableArray<PackageVersionEntry>> entries) =>
        _entries = entries;

    public static CentralPackageVersions Load(AbsolutePath path) =>
        Parse(File.ReadAllText(path));

    public static CentralPackageVersions Parse(string xmlContent)
    {
        var document = XDocument.Parse(xmlContent);
        var entries = ImmutableDictionary.CreateBuilder<string, ImmutableArray<PackageVersionEntry>.Builder>(StringComparer.OrdinalIgnoreCase);

        foreach (var element in document.Descendants().Where(static element => element.Name.LocalName == "PackageVersion"))
        {
            var packageId = (string?)element.Attribute("Include");
            var version = (string?)element.Attribute("Version");

            if (string.IsNullOrWhiteSpace(packageId) || string.IsNullOrWhiteSpace(version))
            {
                throw new InvalidDataException("Every PackageVersion element must define non-empty Include and Version attributes.");
            }

            var targetFrameworks = GetTargetFrameworks(element);

            if (!entries.TryGetValue(packageId, out var packageEntries))
            {
                packageEntries = ImmutableArray.CreateBuilder<PackageVersionEntry>();
                entries[packageId] = packageEntries;
            }

            packageEntries.Add(new PackageVersionEntry(packageId, version, targetFrameworks));
        }

        var result = entries.ToImmutableDictionary(
            static pair => pair.Key,
            static pair => pair.Value.ToImmutable(),
            StringComparer.OrdinalIgnoreCase);

        ValidateNoAmbiguousEntries(result);
        return new CentralPackageVersions(result);
    }

    public string? GetVersion(string packageId, string? targetFramework)
    {
        if (!_entries.TryGetValue(packageId, out var entries))
        {
            return null;
        }

        var matchingEntries = entries
            .Where(entry => entry.AppliesTo(targetFramework))
            .ToImmutableArray();

        if (matchingEntries.Length > 1)
        {
            throw new InvalidDataException($"Package '{packageId}' has multiple centrally managed versions for target framework '{targetFramework}'.");
        }

        return matchingEntries.Length == 1 ? matchingEntries[0].Version : null;
    }

    public ImmutableDictionary<string, string> GetEffectiveVersions(string targetFramework)
    {
        var builder = ImmutableDictionary.CreateBuilder<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var packageId in _entries.Keys)
        {
            var version = GetVersion(packageId, targetFramework);

            if (version is not null)
            {
                builder[packageId] = version;
            }
        }

        return builder.ToImmutable();
    }

    public bool HasAnyEffectiveVersionChange(string packageId, CentralPackageVersions? other)
    {
        var currentSignature = GetSignature(packageId);

        return other is null
            ? currentSignature.Length > 0
            : !string.Equals(currentSignature, other.GetSignature(packageId), StringComparison.Ordinal);
    }

    static ImmutableArray<string> GetTargetFrameworks(XElement element)
    {
        var result = ImmutableArray<string>.Empty;

        for (var current = element; current is not null; current = current.Parent)
        {
            var condition = (string?)current.Attribute("Condition");

            if (!string.IsNullOrWhiteSpace(condition))
            {
                result = TargetFrameworkCondition.Intersect(result, TargetFrameworkCondition.Parse(condition));
            }
        }

        return result;
    }

    static void ValidateNoAmbiguousEntries(ImmutableDictionary<string, ImmutableArray<PackageVersionEntry>> entries)
    {
        foreach (var (packageId, packageEntries) in entries)
        {
            for (var i = 0; i < packageEntries.Length; i++)
            {
                for (var j = i + 1; j < packageEntries.Length; j++)
                {
                    var left = packageEntries[i].TargetFrameworks;
                    var right = packageEntries[j].TargetFrameworks;

                    var overlaps = left.IsEmpty
                        || right.IsEmpty
                        || left.Any(tfm => right.Contains(tfm, StringComparer.OrdinalIgnoreCase));

                    if (overlaps)
                    {
                        throw new InvalidDataException($"Package '{packageId}' has ambiguous centrally managed versions for overlapping target frameworks.");
                    }
                }
            }
        }
    }

    string GetSignature(string packageId)
    {
        if (!_entries.TryGetValue(packageId, out var entries))
        {
            return string.Empty;
        }

        return string.Join(
            "|",
            entries
                .Select(static entry =>
                {
                    var scopes = entry.TargetFrameworks.IsEmpty
                        ? "*"
                        : string.Join(";", entry.TargetFrameworks.Order(StringComparer.OrdinalIgnoreCase));

                    return $"{scopes}={entry.Version}";
                })
                .Order(StringComparer.Ordinal));
    }

    sealed record PackageVersionEntry(string PackageId, string Version, ImmutableArray<string> TargetFrameworks)
    {
        public bool AppliesTo(string? targetFramework) =>
            TargetFrameworks.IsEmpty
            || (targetFramework is not null
                && TargetFrameworks.Contains(targetFramework, StringComparer.OrdinalIgnoreCase));
    }
}
