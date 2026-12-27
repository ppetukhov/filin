using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;

namespace Filin.Generators.Tests;

static partial class GeneratorTestHelper
{
    const string SnapshotSuffix = ".verified.cs";
    const string SnapshotUpdateEnvironmentVariable = "UPDATE_SNAPSHOTS";
    const string SnapshotProjectDirectoryMetadataKey = "SnapshotProjectDirectory";

    static readonly string SnapshotProjectDirectory = ResolveSnapshotProjectDirectory();

    [GeneratedRegex("""(GeneratedCodeAttribute\("Filin\.Generators", ")[^"]+("\))""")]
    private static partial Regex GeneratedCodeVersionRegex();

    public static GeneratorRunResult RunAndAssertCompiles(
        string source,
        IReadOnlyDictionary<string, string>? buildProperties = null,
        bool includeImplicitUsings = true,
        string? assemblyName = null)
    {
        var result = GeneratorHarness.Run(
            source,
            assemblyName: assemblyName ?? "Filin.Generators.Tests.Sample",
            buildProperties: buildProperties,
            includeImplicitUsings: includeImplicitUsings);

        Assert.Empty(result.CompilationErrors);

        return result;
    }

    public static void VerifySources(
        GeneratorRunResult result,
        [CallerFilePath] string sourceFile = "",
        [CallerMemberName] string testName = "")
    {
        var actual = Normalize(FormatSources(result));
        var snapshotPath = Path.Combine(
            SnapshotProjectDirectory,
            $"{Path.GetFileNameWithoutExtension(sourceFile)}.{testName}{SnapshotSuffix}");
        var receivedPath = snapshotPath[..^SnapshotSuffix.Length] + ".received.cs";

        if (string.Equals(Environment.GetEnvironmentVariable(SnapshotUpdateEnvironmentVariable), "1", StringComparison.Ordinal))
        {
            File.WriteAllText(snapshotPath, actual, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            return;
        }

        if (!File.Exists(snapshotPath))
        {
            File.WriteAllText(receivedPath, actual, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            throw new InvalidOperationException($"Snapshot '{snapshotPath}' does not exist. Received snapshot saved to '{receivedPath}'.");
        }

        var expected = Normalize(File.ReadAllText(snapshotPath));

        if (string.Equals(expected, actual, StringComparison.Ordinal))
        {
            return;
        }

        File.WriteAllText(receivedPath, actual, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        throw new InvalidOperationException(
            $"Snapshot mismatch.{Environment.NewLine}" +
            $"Expected: {snapshotPath}{Environment.NewLine}" +
            $"Received: {receivedPath}{Environment.NewLine}" +
            CreateDifferenceMessage(expected, actual));
    }

    static string ResolveSnapshotProjectDirectory()
    {
        var metadata = typeof(GeneratorTestHelper).Assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .SingleOrDefault(static attribute => string.Equals(attribute.Key, SnapshotProjectDirectoryMetadataKey, StringComparison.Ordinal));

        return metadata?.Value
            ?? throw new InvalidOperationException($"Assembly metadata '{SnapshotProjectDirectoryMetadataKey}' is missing.");
    }

    static string FormatSources(GeneratorRunResult result)
    {
        var builder = new StringBuilder();

        foreach (var source in result.Sources)
        {
            if (builder.Length > 0)
            {
                _ = builder.Append('\n');
            }

            _ = builder.Append("// HintName: ").AppendLine(source.HintName);
            _ = builder.AppendLine(source.Text);
        }

        return builder.ToString();
    }

    static string Normalize(string value)
    {
        value = value
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n');

        if (value.StartsWith('\uFEFF'))
        {
            value = value[1..];
        }

        return GeneratedCodeVersionRegex().Replace(value, static match => $"{match.Groups[1].Value}<VERSION>{match.Groups[2].Value}");
    }

    static string CreateDifferenceMessage(string expected, string actual)
    {
        var expectedLines = expected.Split('\n');
        var actualLines = actual.Split('\n');
        var lineCount = Math.Max(expectedLines.Length, actualLines.Length);

        for (var i = 0; i < lineCount; i++)
        {
            var expectedLine = i < expectedLines.Length ? expectedLines[i] : "<missing>";
            var actualLine = i < actualLines.Length ? actualLines[i] : "<missing>";

            if (!string.Equals(expectedLine, actualLine, StringComparison.Ordinal))
            {
                return $"First difference at line {i + 1}:{Environment.NewLine}Expected: {expectedLine}{Environment.NewLine}Actual: {actualLine}";
            }
        }

        return "Snapshots differ in line endings or trailing newline.";
    }
}
