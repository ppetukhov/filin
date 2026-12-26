using System.Collections.Immutable;
using System.Text;
using System.Xml;
using System.Xml.Linq;

using Microsoft.Extensions.Logging;

using Nuke.Common.IO;
using Nuke.Common.ProjectModel;

namespace Release.Automation;

/// <summary>
/// Manages analyzer release tracking metadata analysis and status promotion (Unshipped to Shipped).
/// </summary>
static class AnalyzerReleasesManager
{
    const string ShippedFileName = "AnalyzerReleases.Shipped.md";
    const string UnshippedFileName = "AnalyzerReleases.Unshipped.md";
    const string SectionPrefix = "### ";
    const string NewRulesSection = "New Rules";
    const string RemovedRulesSection = "Removed Rules";
    const string ChangedRulesSection = "Changed Rules";

    const string DefaultUnshippedHeader = """
        ; Unshipped analyzer release
        ; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md
        """;

    const string DefaultShippedHeader = """
        ; Shipped analyzer releases
        ; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md
        """;

    public static VersionBumpType DetermineHybridBumpType(AbsolutePath rootDirectory, Project project, string? baselineTag)
    {
        var hasRemoved = false;
        var hasChanged = false;

        foreach (var unshippedPath in GetReleaseFiles(project, UnshippedFileName))
        {
            foreach (var section in ParseSections(unshippedPath))
            {
                if (!HasEntries(section.Lines))
                {
                    continue;
                }

                if (string.Equals(section.Name, RemovedRulesSection, StringComparison.OrdinalIgnoreCase))
                {
                    hasRemoved = true;
                }
                else if (string.Equals(section.Name, NewRulesSection, StringComparison.OrdinalIgnoreCase)
                      || string.Equals(section.Name, ChangedRulesSection, StringComparison.OrdinalIgnoreCase))
                {
                    hasChanged = true;
                }
            }
        }

        if (hasRemoved)
        {
            return VersionBumpType.Major;
        }

        if (hasChanged)
        {
            return VersionBumpType.Minor;
        }

        if (!string.IsNullOrEmpty(baselineTag))
        {
            var hasAdditions = false;

            foreach (var shippedPath in GetReleaseFiles(project, ShippedFileName))
            {
                var relativeShipped = (RelativePath)rootDirectory.GetRelativePathTo(shippedPath).ToString().Replace('\\', '/');
                var diff = GitTasksHelper.GitDiff(rootDirectory, relativeShipped, baselineTag);

                foreach (var output in diff)
                {
                    var text = output.Text;

                    if (text.StartsWith("---", StringComparison.Ordinal)
                        || text.StartsWith("+++", StringComparison.Ordinal)
                        || text.StartsWith("@@", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    if (text.StartsWith('-'))
                    {
                        if (IsMeaningfulReleaseLine(text[1..]))
                        {
                            return VersionBumpType.Major;
                        }
                    }
                    else if (text.StartsWith('+') && IsMeaningfulReleaseLine(text[1..]))
                    {
                        hasAdditions = true;
                    }
                }
            }

            if (hasAdditions)
            {
                return VersionBumpType.Minor;
            }
        }

        return VersionBumpType.None;
    }

    public static void PromoteUnshippedToShipped(Project project, string version, ILogger logger)
    {
        foreach (var unshippedPath in GetReleaseFiles(project, UnshippedFileName))
        {
            _ = TryPromoteUnshippedFile(project, unshippedPath, version, logger);
        }
    }

    /// <summary>
    /// Returns the directories of the project itself and the projects it references or builds during packaging.
    /// </summary>
    internal static ImmutableList<AbsolutePath> GetRelatedProjectDirectories(Project project)
    {
        var result = ImmutableList<AbsolutePath>.Empty.ToBuilder();
        var visitedProjects = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var visitedDirectories = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        Visit(project.Path);

        return result.ToImmutable();

        void Visit(AbsolutePath projectPath)
        {
            if (!visitedProjects.Add(projectPath.ToString()))
            {
                return;
            }

            var directory = projectPath.Parent;

            if (visitedDirectories.Add(directory.ToString()))
            {
                result.Add(directory);
            }

            if (!projectPath.FileExists())
            {
                return;
            }

            XDocument document;

            try
            {
                document = XDocument.Load(projectPath);
            }
            catch (Exception ex) when (ex is IOException or XmlException)
            {
                return;
            }

            foreach (var element in document.Descendants())
            {
                var rawPaths = element.Name.LocalName switch
                {
                    "MSBuild" => element.Attribute("Projects")?.Value,
                    "ProjectReference" when string.Equals(
                        element.Attribute("OutputItemType")?.Value,
                        "Analyzer",
                        StringComparison.OrdinalIgnoreCase) => element.Attribute("Include")?.Value,
                    _ => null
                };

                if (string.IsNullOrWhiteSpace(rawPaths))
                {
                    continue;
                }

                foreach (var rawPath in rawPaths.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    if (rawPath.Contains("$(", StringComparison.Ordinal)
                        || rawPath.Contains('*', StringComparison.Ordinal)
                        || rawPath.Contains('?', StringComparison.Ordinal))
                    {
                        continue;
                    }

                    var referencedPath = directory / rawPath.Replace('\\', '/');

                    if (!string.Equals(Path.GetExtension(referencedPath.ToString()), ".csproj", StringComparison.OrdinalIgnoreCase)
                        || !referencedPath.FileExists())
                    {
                        continue;
                    }

                    Visit(referencedPath);
                }
            }
        }
    }

    static bool TryPromoteUnshippedFile(Project project, AbsolutePath unshippedPath, string version, ILogger logger)
    {
        var sections = ParseSections(unshippedPath).Where(section => HasEntries(section.Lines)).ToImmutableList();

        if (sections.IsEmpty)
        {
            return false;
        }

        var shippedPath = unshippedPath.Parent / ShippedFileName;
        var shippedText = shippedPath.FileExists() ? File.ReadAllText(shippedPath) : string.Empty;
        var unshippedText = File.ReadAllText(unshippedPath);
        var newline = DetectNewline(shippedText.Length > 0 ? shippedText : unshippedText);
        var normalizedShipped = NormalizeNewlines(shippedText).TrimEnd();

        if (normalizedShipped.Length == 0)
        {
            normalizedShipped = NormalizeNewlines(DefaultShippedHeader);
        }

        var releaseHeading = $"## Release {version}";

        if (normalizedShipped
            .Split('\n')
            .Any(line => string.Equals(line.TrimEnd(), releaseHeading, StringComparison.Ordinal)))
        {
            throw new InvalidOperationException(
                $"'{shippedPath}' already contains a release section for version '{version}'.");
        }

        var blockLines = new List<string> { releaseHeading };

        foreach (var section in sections)
        {
            blockLines.Add(string.Empty);
            blockLines.Add($"{SectionPrefix}{section.Name}");
            blockLines.AddRange(section.Lines);
        }

        var updatedShipped = $"{normalizedShipped}\n\n{string.Join('\n', blockLines)}\n";
        File.WriteAllText(shippedPath, ApplyNewlines(updatedShipped, newline), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

        var headerLines = ExtractHeaderLines(File.ReadAllLines(unshippedPath));

        if (headerLines.Count == 0)
        {
            headerLines = [.. NormalizeNewlines(DefaultUnshippedHeader).Split('\n')];
        }

        var unshippedNewline = DetectNewline(unshippedText);
        var resetUnshipped = $"{string.Join('\n', headerLines)}\n";
        File.WriteAllText(unshippedPath, ApplyNewlines(resetUnshipped, unshippedNewline), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

        logger.PromotedAnalyzerReleases(project.Name, version);
        return true;
    }

    static ImmutableList<AbsolutePath> GetReleaseFiles(Project project, string fileName)
    {
        var files = ImmutableList<AbsolutePath>.Empty.ToBuilder();

        foreach (var directory in GetRelatedProjectDirectories(project))
        {
            var path = directory / fileName;

            if (path.FileExists() && !files.Contains(path))
            {
                files.Add(path);
            }
        }

        return files.ToImmutable();
    }

    static ImmutableList<AnalyzerReleaseSection> ParseSections(AbsolutePath path)
    {
        if (!path.FileExists())
        {
            return [];
        }

        var sections = ImmutableList<AnalyzerReleaseSection>.Empty.ToBuilder();
        string? currentName = null;
        List<string>? currentLines = null;

        foreach (var rawLine in File.ReadAllLines(path))
        {
            if (rawLine.StartsWith(SectionPrefix, StringComparison.Ordinal))
            {
                Flush();
                currentName = rawLine[SectionPrefix.Length..].Trim();
                currentLines = [];
                continue;
            }

            currentLines?.Add(rawLine);
        }

        Flush();

        return sections.ToImmutable();

        void Flush()
        {
            if (currentName is null || currentLines is null)
            {
                return;
            }

            var trimmedLines = TrimBlankLines(currentLines);

            if (currentName.Length > 0 && trimmedLines.Count > 0)
            {
                sections.Add(new AnalyzerReleaseSection(currentName, trimmedLines));
            }

            currentName = null;
            currentLines = null;
        }
    }

    static ImmutableList<string> TrimBlankLines(List<string> lines)
    {
        var start = 0;

        while (start < lines.Count && string.IsNullOrWhiteSpace(lines[start]))
        {
            start++;
        }

        var end = lines.Count - 1;

        while (end >= start && string.IsNullOrWhiteSpace(lines[end]))
        {
            end--;
        }

        if (end < start)
        {
            return [];
        }

        var result = ImmutableList<string>.Empty.ToBuilder();

        for (var i = start; i <= end; i++)
        {
            result.Add(lines[i]);
        }

        return result.ToImmutable();
    }

    static bool HasEntries(IReadOnlyList<string> lines)
    {
        foreach (var rawLine in lines)
        {
            var line = rawLine.Trim();

            if (line.Length == 0
                || line.StartsWith(';')
                || line.StartsWith('#'))
            {
                continue;
            }

            if (IsTableHeader(line) || IsTableSeparator(line))
            {
                continue;
            }

            if (line.Contains('|', StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    static bool IsMeaningfulReleaseLine(string rawLine)
    {
        var line = rawLine.Trim();

        if (line.Length == 0
            || line.StartsWith(';')
            || line.StartsWith('#'))
        {
            return false;
        }

        if (IsTableHeader(line) || IsTableSeparator(line))
        {
            return false;
        }

        return line.Contains('|', StringComparison.Ordinal);
    }

    static bool IsTableHeader(string line) =>
        line.StartsWith("Rule ID", StringComparison.OrdinalIgnoreCase);

    static bool IsTableSeparator(string line)
    {
        var hasSeparator = false;

        foreach (var character in line)
        {
            if (character is '-' or ':')
            {
                hasSeparator = true;
                continue;
            }

            if (character == '|' || char.IsWhiteSpace(character))
            {
                continue;
            }

            return false;
        }

        return hasSeparator;
    }

    static List<string> ExtractHeaderLines(IReadOnlyList<string> lines)
    {
        var headerLines = new List<string>();

        foreach (var rawLine in lines)
        {
            if (rawLine.StartsWith(SectionPrefix, StringComparison.Ordinal))
            {
                break;
            }

            if (!string.IsNullOrWhiteSpace(rawLine))
            {
                headerLines.Add(rawLine.TrimEnd());
            }
        }

        return headerLines;
    }

    static string DetectNewline(string text)
    {
        if (text.Contains("\r\n", StringComparison.Ordinal))
        {
            return "\r\n";
        }

        if (text.Contains('\n', StringComparison.Ordinal))
        {
            return "\n";
        }

        return Environment.NewLine;
    }

    static string NormalizeNewlines(string text) =>
        text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');

    static string ApplyNewlines(string text, string newline)
    {
        var normalized = NormalizeNewlines(text);

        return newline == "\n"
            ? normalized
            : normalized.Replace("\n", newline, StringComparison.Ordinal);
    }

    sealed record AnalyzerReleaseSection(string Name, ImmutableList<string> Lines);
}
