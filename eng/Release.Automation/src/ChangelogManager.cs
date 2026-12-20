using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

using Microsoft.Extensions.Logging;

using Nuke.Common.IO;

namespace Release.Automation;

/// <summary>
/// Generates Keep a Changelog sections from conventional commits for stable releases.
/// </summary>
static partial class ChangelogManager
{
    const string UnreleasedHeading = "## [Unreleased]";
    const string DefaultChangelogHeader = """
        # Changelog

        All notable changes to this project are documented in this file.

        The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

        ## [Unreleased]
        """;
    const string MaintenanceReleaseEntry = "Maintenance release.";

    [GeneratedRegex(
        @"^(?<type>[a-zA-Z]+)(?:\((?<scope>[^)]+)\))?(?<breaking>!)?:\s*(?<description>.+)$",
        RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture,
        matchTimeoutMilliseconds: 1000)]
    private static partial Regex ConventionalCommitRegex();

    [GeneratedRegex(
        @"BREAKING[\s-]CHANGE:\s*(?<description>[^\r\n]+)",
        RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture,
        matchTimeoutMilliseconds: 1000)]
    private static partial Regex BreakingFooterRegex();

    [GeneratedRegex(
        @"security\s+patch|security\s+fix|cve-\d{4}-\d{4,7}|ghsa-[a-z0-9]{4}-[a-z0-9]{4}-[a-z0-9]{4}|vulnerability|xss|sqli|csrf|rce",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        matchTimeoutMilliseconds: 2000)]
    private static partial Regex SecurityMarkerRegex();

    /// <summary>
    /// Appends release sections for stable releases to the changelog file.
    /// </summary>
    public static void Update(
        AbsolutePath rootDirectory,
        RelativePath changelogFile,
        IReadOnlyCollection<ProjectReleaseContext> releasedProjects,
        ReleaseChannel channel,
        ILogger logger,
        DateOnly? releaseDate = null)
    {
        if (channel != ReleaseChannel.Stable || releasedProjects.Count == 0)
        {
            return;
        }

        var changelogPath = rootDirectory / changelogFile;
        var newline = Environment.NewLine;
        var existingText = string.Empty;

        if (changelogPath.FileExists())
        {
            existingText = File.ReadAllText(changelogPath);
            newline = existingText.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        }
        else
        {
            existingText = DefaultChangelogHeader;
        }

        var normalizedText = existingText.Replace("\r\n", "\n", StringComparison.Ordinal);
        var date = (releaseDate ?? DateOnly.FromDateTime(DateTime.UtcNow)).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var sectionBlocks = new List<List<string>>();
        var addedProjects = new List<ProjectReleaseContext>();

        foreach (var project in releasedProjects.OrderBy(p => p.Project.Name, StringComparer.Ordinal))
        {
            var heading = $"## [{project.Project.Name} {project.CalculatedVersion}] - {date}";

            if (ContainsHeading(normalizedText, heading))
            {
                logger.ChangelogSectionSkipped(project.Project.Name, project.CalculatedVersion);
                continue;
            }

            sectionBlocks.Add(BuildSection(project, heading, channel));
            addedProjects.Add(project);
        }

        if (sectionBlocks.Count == 0)
        {
            return;
        }

        var updatedText = InsertSections(normalizedText, sectionBlocks, newline);

        File.WriteAllText(changelogPath, updatedText, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

        foreach (var project in addedProjects)
        {
            logger.ChangelogSectionAdded(project.Project.Name, project.CalculatedVersion);
        }
    }

    /// <summary>
    /// Writes per-package release notes markdown files into the artifacts directory for explicit releases.
    /// </summary>
    public static void WriteReleaseNotes(
        AbsolutePath artifactsDirectory,
        IReadOnlyCollection<ProjectReleaseContext> releasedProjects,
        ReleaseChannel channel,
        ILogger logger)
    {
        if (!channel.IsExplicitRelease || releasedProjects.Count == 0)
        {
            return;
        }

        var notesDirectory = artifactsDirectory / "release-notes";
        Directory.CreateDirectory(notesDirectory);

        foreach (var project in releasedProjects.OrderBy(p => p.Project.Name, StringComparer.Ordinal))
        {
            var tagName = $"{project.Project.Name}-v{project.CalculatedVersion}";
            var lines = BuildReleaseNotesBody(project, channel);
            var content = string.Join('\n', lines) + "\n";
            var notesPath = notesDirectory / $"{tagName}.md";

            File.WriteAllText(notesPath, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            logger.ReleaseNotesWritten(tagName);
        }
    }

    static bool ContainsHeading(string text, string heading)
    {
        foreach (var line in text.Split('\n'))
        {
            if (string.Equals(line.TrimEnd(), heading, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    static List<string> BuildSection(
        ProjectReleaseContext project,
        string heading,
        ReleaseChannel channel)
    {
        var lines = new List<string> { heading };
        var body = BuildReleaseNotesBody(project, channel);

        if (body.Count > 0)
        {
            lines.Add(string.Empty);
            lines.AddRange(body);
        }

        return lines;
    }

    static List<string> BuildReleaseNotesBody(ProjectReleaseContext project, ReleaseChannel channel)
    {
        var entries = new Dictionary<NoteCategory, List<string>>
        {
            [NoteCategory.Added] = [],
            [NoteCategory.Changed] = [],
            [NoteCategory.Fixed] = [],
            [NoteCategory.Security] = [],
        };

        var baselineTag = ResolveBaselineTag(project, channel);
        var commits = GitTasksHelper.GetStructuredCommits(
            project.RootDirectory,
            (RelativePath)project.ReleativePath,
            baselineTag);

        foreach (var commit in commits)
        {
            var entry = TryCreateEntry(commit);

            if (entry is null)
            {
                continue;
            }

            entries[entry.Value.Category].Add(entry.Value.Text);
        }

        if (entries.Values.All(list => list.Count == 0))
        {
            entries[NoteCategory.Changed].Add(MaintenanceReleaseEntry);
        }

        var lines = new List<string>();

        foreach (var category in new[] { NoteCategory.Added, NoteCategory.Changed, NoteCategory.Fixed, NoteCategory.Security })
        {
            var categoryEntries = entries[category];

            if (categoryEntries.Count == 0)
            {
                continue;
            }

            if (lines.Count > 0)
            {
                lines.Add(string.Empty);
            }

            lines.Add($"### {category}");

            foreach (var entry in categoryEntries)
            {
                lines.Add($"- {entry}");
            }
        }

        return lines;
    }

    static string? ResolveBaselineTag(ProjectReleaseContext project, ReleaseChannel channel)
    {
        var baselineTag = project.BaselineTag;

        if (channel != ReleaseChannel.Stable || string.IsNullOrEmpty(baselineTag))
        {
            return baselineTag;
        }

        var prefix = $"{project.Project.Name}-v";

        if (!baselineTag.StartsWith(prefix, StringComparison.Ordinal))
        {
            return baselineTag;
        }

        var version = baselineTag[prefix.Length..];

        if (!version.Contains('-', StringComparison.Ordinal))
        {
            return baselineTag;
        }

        return GitTasksHelper.GetLatestStableTag(project.RootDirectory, project.Project.Name) ?? baselineTag;
    }

    static (NoteCategory Category, string Text)? TryCreateEntry(GitCommit commit)
    {
        var match = ConventionalCommitRegex().Match(commit.Subject);

        if (!match.Success)
        {
            return null;
        }

#pragma warning disable CA1308 // Normalize strings to uppercase
        var type = match.Groups["type"].Value.ToLowerInvariant();
#pragma warning restore CA1308 // Normalize strings to uppercase

        if (IsIgnoredType(type))
        {
            return null;
        }

        var isBreaking = match.Groups["breaking"].Success
                         || BreakingFooterRegex().IsMatch(commit.Body)
                         || BreakingFooterRegex().IsMatch(commit.Subject);
        var category = Classify(type, commit, isBreaking);

        if (category is null)
        {
            return null;
        }

        var description = match.Groups["description"].Value.Trim();
        var scope = match.Groups["scope"].Success ? match.Groups["scope"].Value.Trim() : null;
        var text = description;

        if (!string.IsNullOrEmpty(scope))
        {
            text = $"**{scope}:** {text}";
        }

        if (isBreaking)
        {
            text = $"**BREAKING:** {text}";
        }

        return (category.Value, text);
    }

    static bool IsIgnoredType(string type) =>
        type is "chore" or "docs" or "doc" or "test" or "tests" or "ci" or "build" or "style";

    static NoteCategory? Classify(string type, GitCommit commit, bool isBreaking)
    {
        var message = $"{commit.Subject}\n{commit.Body}";

        if (type is "sec" or "security" || SecurityMarkerRegex().IsMatch(message))
        {
            return NoteCategory.Security;
        }

        if (isBreaking)
        {
            return NoteCategory.Changed;
        }

        return type switch
        {
            "feat" => NoteCategory.Added,
            "fix" => NoteCategory.Fixed,
            "perf" or "refactor" => NoteCategory.Changed,
            _ => null,
        };
    }

    static string InsertSections(string normalizedText, List<List<string>> sectionBlocks, string newline)
    {
        var lines = normalizedText.Split('\n').ToList();

        while (lines.Count > 0 && lines[^1].Length == 0)
        {
            lines.RemoveAt(lines.Count - 1);
        }

        var insertIndex = FindInsertionIndex(lines);
        var prefix = lines.Take(insertIndex).ToList();

        while (prefix.Count > 0 && prefix[^1].Length == 0)
        {
            prefix.RemoveAt(prefix.Count - 1);
        }

        var suffix = lines.Skip(insertIndex).ToList();
        var result = new List<string>();
        result.AddRange(prefix);

        if (prefix.Count > 0)
        {
            result.Add(string.Empty);
        }

        for (var i = 0; i < sectionBlocks.Count; i++)
        {
            if (i > 0)
            {
                result.Add(string.Empty);
            }

            result.AddRange(sectionBlocks[i]);
        }

        if (suffix.Count > 0)
        {
            result.Add(string.Empty);
            result.AddRange(suffix);
        }

        return string.Join(newline, result) + newline;
    }

    static int FindInsertionIndex(List<string> lines)
    {
        var unreleasedIndex = lines.FindIndex(line =>
            line.TrimEnd().StartsWith(UnreleasedHeading, StringComparison.OrdinalIgnoreCase));

        if (unreleasedIndex >= 0)
        {
            for (var i = unreleasedIndex + 1; i < lines.Count; i++)
            {
                if (lines[i].StartsWith("## ", StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return lines.Count;
        }

        var firstSectionIndex = lines.FindIndex(line => line.StartsWith("## ", StringComparison.Ordinal));

        return firstSectionIndex >= 0 ? firstSectionIndex : lines.Count;
    }

    enum NoteCategory
    {
        Added,
        Changed,
        Fixed,
        Security,
    }
}
