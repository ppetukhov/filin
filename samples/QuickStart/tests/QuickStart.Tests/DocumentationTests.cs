using System.Text.RegularExpressions;

namespace QuickStart.Tests;

public sealed partial class DocumentationTests
{
    static readonly string RepositoryRoot = FindRepositoryRoot();

    [Fact]
    public void EnglishAndRussianDocumentationHaveSameFiles()
    {
        var en = Directory.GetFiles(Path.Combine(RepositoryRoot, "docs", "en"), "*.md", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(Path.Combine(RepositoryRoot, "docs", "en"), path))
            .Select(path => path.Replace('\\', '/'))
            .Order(StringComparer.Ordinal)
            .ToArray();

        var ru = Directory.GetFiles(Path.Combine(RepositoryRoot, "docs", "ru"), "*.md", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(Path.Combine(RepositoryRoot, "docs", "ru"), path))
            .Select(path => path.Replace('\\', '/'))
            .Order(StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(en, ru);
    }

    [Fact]
    public void PackageReadmesHaveRussianTranslationsAndLanguageSwitchers()
    {
        var packages = new[]
        {
            "Filin",
            "Filin.Abstractions",
            "Filin.EventStore.Postgres",
            "Filin.ProjectionStore.AdoNet"
        };

        foreach (var package in packages)
        {
            var directory = Path.Combine(RepositoryRoot, "src", package, "src");
            var english = Path.Combine(directory, "README.md");
            var russian = Path.Combine(directory, "README.ru.md");

            Assert.True(File.Exists(english), $"Missing '{english}'.");
            Assert.True(File.Exists(russian), $"Missing '{russian}'.");

            var englishContent = File.ReadAllText(english);
            var russianContent = File.ReadAllText(russian);

            Assert.Contains("/README.md)", englishContent, StringComparison.Ordinal);
            Assert.Contains("/README.ru.md)", englishContent, StringComparison.Ordinal);
            Assert.Contains("/README.md)", russianContent, StringComparison.Ordinal);
            Assert.Contains("/README.ru.md)", russianContent, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void DocumentationSnippetsMatchSampleSources()
    {
        var snippets = LoadSampleSnippets();
        var docs = Directory.GetFiles(Path.Combine(RepositoryRoot, "docs"), "*.md", SearchOption.AllDirectories)
            .Append(Path.Combine(RepositoryRoot, "README.md"))
            .Append(Path.Combine(RepositoryRoot, "README.ru.md"))
            .Where(File.Exists);

        foreach (var document in docs)
        {
            var content = File.ReadAllText(document);

            foreach (Match match in SnippetRegex().Matches(content))
            {
                var name = match.Groups["name"].Value;
                var code = Normalize(match.Groups["code"].Value);

                Assert.True(
                    snippets.TryGetValue(name, out var expected),
                    $"Unknown snippet '{name}' in '{Path.GetRelativePath(RepositoryRoot, document)}'.");

                Assert.Equal(expected, code);
            }
        }
    }

    static Dictionary<string, string> LoadSampleSnippets()
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        var files = Directory.GetFiles(Path.Combine(RepositoryRoot, "samples", "QuickStart"), "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}tests{Path.DirectorySeparatorChar}", StringComparison.Ordinal));

        foreach (var file in files)
        {
            var content = File.ReadAllText(file);

            foreach (Match match in SourceSnippetRegex().Matches(content))
            {
                result[match.Groups["name"].Value] = Normalize(match.Groups["code"].Value);
            }
        }

        return result;
    }

    static string Normalize(string value) =>
        string.Join('\n', value.Replace("\r\n", "\n", StringComparison.Ordinal)
            .Split('\n')
            .Select(static line => line.TrimEnd()))
            .Trim();

    static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (Directory.Exists(Path.Combine(directory.FullName, "docs", "en"))
                && File.Exists(Path.Combine(directory.FullName, "Filin.slnx")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Could not find repository root.");
    }

    [GeneratedRegex(@"<!--\s*snippet:(?<name>[\w-]+)\s*-->\s*```[^\n]*\n(?<code>.*?)```\s*<!--\s*endsnippet\s*-->", RegexOptions.Singleline)]
    private static partial Regex SnippetRegex();

    [GeneratedRegex(@"// <snippet:(?<name>[\w-]+)>\r?\n(?<code>.*?)// </snippet:\k<name>>", RegexOptions.Singleline)]
    private static partial Regex SourceSnippetRegex();
}
