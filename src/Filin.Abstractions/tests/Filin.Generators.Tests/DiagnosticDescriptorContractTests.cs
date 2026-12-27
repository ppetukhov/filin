using System.Collections;
using System.Globalization;
using System.Resources;
using System.Text.RegularExpressions;

using Filin.CodeFixes;

using Microsoft.CodeAnalysis;

namespace Filin.Generators.Tests;

public sealed class DiagnosticDescriptorContractTests
{
    static readonly (DiagnosticDescriptor Descriptor, string Block, string Category)[] Descriptors =
    [
        (DiagnosticDescriptors.MissingPartialModifier, "1", "Usage"),
        (DiagnosticDescriptors.MissingDeciderAttribute, "2", "Usage"),
        (DiagnosticDescriptors.MissingDeciderInterface, "2", "Usage"),
        (DiagnosticDescriptors.MissingProjectorAttribute, "2", "Usage"),
        (DiagnosticDescriptors.MissingProjectorInterface, "2", "Usage"),
        (DiagnosticDescriptors.InvalidProjectorName, "2", "Naming"),
        (DiagnosticDescriptors.InvalidChainedProjector, "2", "Design"),
        (DiagnosticDescriptors.InvalidChainStageTag, "2", "Design"),
        (DiagnosticDescriptors.DuplicateChainStageEventType, "2", "Design"),
        (DiagnosticDescriptors.UnknownQueryEventType, "3", "Design"),
        (DiagnosticDescriptors.InvalidEventTypeName, "3", "Naming"),
        (DiagnosticDescriptors.UnusedEventType, "3", "Design"),
        (DiagnosticDescriptors.DuplicateEventType, "3", "Design"),
        (DiagnosticDescriptors.UnmatchedQueryTagParameter, "4", "Design"),
        (DiagnosticDescriptors.UnmatchedQueryTag, "4", "Design"),
        (DiagnosticDescriptors.MissingQueryEventTypes, "4", "Usage"),
        (DiagnosticDescriptors.MissingProjectorQueryEventTypes, "4", "Usage"),
        (DiagnosticDescriptors.UnusedCommandQueryEventTag, "5", "Design"),
        (DiagnosticDescriptors.InvalidTagName, "5", "Naming")
    ];

    static readonly HashSet<string> StandardCategories =
    [
        "Design", "Usage", "Performance", "Security", "Reliability", "Maintainability", "Style", "Naming"
    ];

    [Fact]
    public void Descriptors_FollowIdsCategoriesTitlesAndHelpLinks()
    {
        var repoRoot = FindRepoRoot();
        var englishDocs = File.ReadAllText(Path.Combine(repoRoot, "docs", "en", "analyzer-rules.md"));
        var russianDocs = File.ReadAllText(Path.Combine(repoRoot, "docs", "ru", "analyzer-rules.md"));
        var releasesDirectory = Path.Combine(
            repoRoot,
            "src",
            "Filin.Abstractions",
            "gen",
            "Filin.Generators");
        var unshippedReleases = File.ReadAllText(Path.Combine(releasesDirectory, "AnalyzerReleases.Unshipped.md"));
        var shippedReleases = File.ReadAllText(Path.Combine(releasesDirectory, "AnalyzerReleases.Shipped.md"));
        var releases = unshippedReleases + Environment.NewLine + shippedReleases;
        var invariantCulture = CultureInfo.InvariantCulture;

        Assert.Equal(Descriptors.Length, Descriptors.Select(static item => item.Descriptor.Id).Distinct(StringComparer.Ordinal).Count());

        foreach (var (descriptor, block, category) in Descriptors)
        {
            Assert.Matches("^FILIN[1-9][0-9][1-9]$", descriptor.Id);
            Assert.Equal(block, descriptor.Id.Substring("FILIN".Length, 1));
            Assert.NotEqual('0', descriptor.Id[^1]);
            Assert.Contains(category, StandardCategories);
            Assert.Equal(category, descriptor.Category);
            Assert.Equal(DiagnosticSeverity.Warning, descriptor.DefaultSeverity);

            var expectedHelpLink = "https://github.com/ppetukhov/filin/blob/main/docs/en/analyzer-rules.md#filin" +
                descriptor.Id["FILIN".Length..];
            Assert.Equal(expectedHelpLink, descriptor.HelpLinkUri);

            var title = descriptor.Title.ToString(invariantCulture);
            Assert.False(string.IsNullOrWhiteSpace(title));
            Assert.DoesNotContain("{", title, StringComparison.Ordinal);
            Assert.DoesNotContain(".", title, StringComparison.Ordinal);
            Assert.InRange(title.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length, 3, 6);
            Assert.EndsWith(".", descriptor.MessageFormat.ToString(invariantCulture), StringComparison.Ordinal);
            Assert.False(string.IsNullOrWhiteSpace(descriptor.Description.ToString(invariantCulture)));

            Assert.Contains("## " + descriptor.Id, englishDocs, StringComparison.Ordinal);
            Assert.Contains("## " + descriptor.Id, russianDocs, StringComparison.Ordinal);
            Assert.Equal(category, ReadDocumentedCategory(englishDocs, descriptor.Id, "**Category:**"));
            Assert.Equal(category, ReadDocumentedCategory(russianDocs, descriptor.Id, "**Категория:**"));
            Assert.Contains(
                descriptor.Id + " | " + category + " | Warning |",
                releases,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Resources_HaveMatchingKeysAndPlaceholders()
    {
        AssertResourceParity(new ResourceManager("Filin.Generators.Resources", typeof(DiagnosticDescriptors).Assembly));
        AssertResourceParity(new ResourceManager("Filin.CodeFixes.Resources", typeof(Localization).Assembly));
    }

    static void AssertResourceParity(ResourceManager resourceManager)
    {
        var english = ReadResources(resourceManager, CultureInfo.InvariantCulture);
        var russian = ReadResources(resourceManager, CultureInfo.GetCultureInfo("ru"));

        Assert.NotEmpty(english);
        Assert.Equal(english.Keys.OrderBy(static key => key, StringComparer.Ordinal), russian.Keys.OrderBy(static key => key, StringComparer.Ordinal));

        foreach (var (key, englishValue) in english)
        {
            Assert.False(string.IsNullOrWhiteSpace(englishValue), key);
            Assert.False(string.IsNullOrWhiteSpace(russian[key]), key);
            Assert.Equal(GetPlaceholders(englishValue), GetPlaceholders(russian[key]));
        }
    }

    static Dictionary<string, string> ReadResources(ResourceManager resourceManager, CultureInfo culture)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        var set = resourceManager.GetResourceSet(culture, createIfNotExists: true, tryParents: true)
            ?? throw new InvalidOperationException("Resource set was not found for culture " + culture.Name + ".");

        foreach (DictionaryEntry entry in set)
        {
            result[(string)entry.Key] = (string)entry.Value!;
        }

        return result;
    }

    static string[] GetPlaceholders(string value) =>
        [.. Regex.Matches(value, @"\{(\d+)(?:[^}]*)\}").Select(static match => match.Groups[1].Value)];

    static string ReadDocumentedCategory(string docs, string id, string prefix)
    {
        var heading = "## " + id;
        var start = docs.IndexOf(heading, StringComparison.Ordinal);

        Assert.True(start >= 0, "Missing docs heading " + heading);

        var nextHeading = docs.IndexOf("\n## ", start + heading.Length, StringComparison.Ordinal);
        var section = nextHeading < 0
            ? docs[start..]
            : docs[start..nextHeading];
        var lines = section.Split('\n');
        var categoryLine = Assert.Single(lines, line => line.StartsWith(prefix, StringComparison.Ordinal));
        var trimmed = categoryLine.TrimEnd();
        var startTick = trimmed.IndexOf('`', StringComparison.Ordinal);
        var endTick = trimmed.Length - 1;

        Assert.True(startTick >= 0 && endTick > startTick && trimmed[endTick] == '`', "Missing category in docs section " + id);

        return trimmed[(startTick + 1)..endTick];
    }

    static string FindRepoRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "docs", "en", "analyzer-rules.md")))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException("Repository root with docs/en/analyzer-rules.md was not found.");
    }
}
