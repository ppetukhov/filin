using System.Collections.Immutable;
using System.Text;
using System.Xml.Linq;

using Microsoft.Build.Construction;

using Nuke.Common.IO;
using Nuke.Common.ProjectModel;

namespace Release.Automation;

/// <summary>
/// Reads the target frameworks and package references of a project without a full MSBuild evaluation.
/// </summary>
sealed class ProjectPackageReferences
{
    ProjectPackageReferences(ImmutableArray<string> targetFrameworks, ImmutableList<PackageReferenceInfo> packageReferences)
    {
        TargetFrameworks = targetFrameworks;
        PackageReferences = packageReferences;
    }

    public ImmutableArray<string> TargetFrameworks { get; }

    public ImmutableList<PackageReferenceInfo> PackageReferences { get; }

    public static ProjectPackageReferences Load(Project project, AbsolutePath rootDirectory)
    {
        var properties = LoadGlobalProperties(rootDirectory);
        var root = ProjectRootElement.Open(project.Path);

        foreach (var property in root.Properties)
        {
            if (!string.IsNullOrWhiteSpace(property.Condition))
            {
                continue;
            }

            properties[property.Name] = ExpandProperties(property.Value, properties);
        }

        var targetFrameworks = GetTargetFrameworks(root, properties);
        var packageReferences = ImmutableList<PackageReferenceInfo>.Empty.ToBuilder();

        foreach (var item in root.Items.Where(static item => string.Equals(item.ItemType, "PackageReference", StringComparison.OrdinalIgnoreCase)))
        {
            var packageId = item.Include;

            if (string.IsNullOrWhiteSpace(packageId))
            {
                continue;
            }

            var itemTargetFrameworks = GetItemTargetFrameworks(item);
            packageReferences.Add(new PackageReferenceInfo(packageId, itemTargetFrameworks));
        }

        return new ProjectPackageReferences(targetFrameworks, packageReferences.ToImmutable());
    }

    public static string ExpandProperties(string value, IReadOnlyDictionary<string, string> properties)
    {
        var result = value;

        for (var iteration = 0; iteration < 10; iteration++)
        {
            var builder = new StringBuilder();
            var changed = false;
            var position = 0;

            while (position < result.Length)
            {
                var start = result.IndexOf("$(", position, StringComparison.Ordinal);

                if (start < 0)
                {
                    _ = builder.Append(result, position, result.Length - position);
                    break;
                }

                _ = builder.Append(result, position, start - position);

                var end = result.IndexOf(')', start + 2);

                if (end < 0)
                {
                    _ = builder.Append(result, start, result.Length - start);
                    break;
                }

                var propertyName = result[(start + 2)..end];

                if (properties.TryGetValue(propertyName, out var replacement))
                {
                    _ = builder.Append(replacement);
                    changed = true;
                }
                else
                {
                    _ = builder.Append(result, start, end - start + 1);
                }

                position = end + 1;
            }

            result = builder.ToString();

            if (!changed)
            {
                break;
            }
        }

        return result;
    }

    static ImmutableArray<string> GetTargetFrameworks(ProjectRootElement root, IReadOnlyDictionary<string, string> properties)
    {
        var targetFrameworksValue = GetPropertyValue(root, "TargetFrameworks");
        var targetFrameworkValue = GetPropertyValue(root, "TargetFramework");

        var value = !string.IsNullOrWhiteSpace(targetFrameworksValue) ? targetFrameworksValue : targetFrameworkValue;

        if (string.IsNullOrWhiteSpace(value))
        {
            return [];
        }

        value = ExpandProperties(value, properties);

        if (value.Contains("$(", StringComparison.Ordinal))
        {
            throw new InvalidDataException($"Project '{root.FullPath}' has unresolved target framework property references: '{value}'.");
        }

        return
        [
            .. value
                .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase)
        ];
    }

    static string? GetPropertyValue(ProjectRootElement root, string propertyName) =>
        root.Properties
            .Where(property => string.Equals(property.Name, propertyName, StringComparison.OrdinalIgnoreCase)
                && string.IsNullOrWhiteSpace(property.Condition))
            .Select(static property => property.Value)
            .LastOrDefault();

    static ImmutableArray<string> GetItemTargetFrameworks(ProjectItemElement item)
    {
        var result = ImmutableArray<string>.Empty;

        for (ProjectElement? current = item; current is not null; current = current.Parent)
        {
            var condition = current.Condition;

            if (!string.IsNullOrWhiteSpace(condition))
            {
                result = TargetFrameworkCondition.Intersect(result, TargetFrameworkCondition.Parse(condition));
            }
        }

        return result;
    }

    static Dictionary<string, string> LoadGlobalProperties(AbsolutePath rootDirectory)
    {
        var properties = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var directoryBuildProps = rootDirectory / "Directory.Build.props";

        if (File.Exists(directoryBuildProps))
        {
            HashSet<string> visited = [with(comparer: StringComparer.OrdinalIgnoreCase)];
            LoadPropsFile(directoryBuildProps, properties, visited);
        }

        return properties;
    }

    static void LoadPropsFile(AbsolutePath path, Dictionary<string, string> properties, HashSet<string> visited)
    {
        var fullPath = Path.GetFullPath(path);

        if (!visited.Add(fullPath) || !File.Exists(fullPath))
        {
            return;
        }

        var document = XDocument.Load(fullPath);
        var directory = Path.GetDirectoryName(fullPath) ?? string.Empty;

        properties["MSBuildThisFileDirectory"] = directory.EndsWith(Path.DirectorySeparatorChar)
            ? directory
            : directory + Path.DirectorySeparatorChar;

        foreach (var element in document.Root?.Elements() ?? [])
        {
            if (element.Name.LocalName == "PropertyGroup")
            {
                foreach (var property in element.Elements())
                {
                    if (!string.IsNullOrWhiteSpace((string?)property.Attribute("Condition")))
                    {
                        continue;
                    }

                    properties[property.Name.LocalName] = ExpandProperties(property.Value.Trim(), properties);
                }
            }
            else if (element.Name.LocalName == "Import")
            {
                var projectAttribute = (string?)element.Attribute("Project");

                if (string.IsNullOrWhiteSpace(projectAttribute))
                {
                    continue;
                }

                var expanded = ExpandProperties(projectAttribute, properties);

                if (expanded.Contains("$(", StringComparison.Ordinal))
                {
                    continue;
                }

                var importPath = Path.GetFullPath(Path.Combine(directory, expanded.Replace('\\', Path.DirectorySeparatorChar).Replace('/', Path.DirectorySeparatorChar)));
                LoadPropsFile((AbsolutePath)importPath, properties, visited);
            }
        }
    }

    /// <summary>
    /// Represents a package reference and the target frameworks it applies to. Empty target frameworks means all target frameworks.
    /// </summary>
    internal sealed record PackageReferenceInfo(string PackageId, ImmutableArray<string> TargetFrameworks);
}
