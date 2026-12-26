using System.Globalization;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Filin.Generators.Tests;

public sealed class UnusedEventTypeAnalyzerEdgeTests
{
    [Fact]
    public async Task MalformedEventTypeAttributes_DoNotCrashOrReportUnusedTypes()
    {
        const string source = """
            using Filin;

            namespace Sample;

            public static class Versions
            {
                public static readonly uint Value = 1;
            }

            [EventType("NonConstantVersion", Versions.Value)]
            public sealed class NonConstantVersionEvent;

            [EventType("NegativeVersion", -1)]
            public sealed class NegativeVersionEvent;

            [EventType]
            public sealed class MissingArgumentsEvent;

            [EventType("Valid")]
            public sealed class ValidEvent;
            """;

        var compilation = GeneratorHarness.CreateCompilation(source);
        var allDiagnostics = await compilation
            .WithAnalyzers([new UnusedEventTypeAnalyzer()])
            .GetAnalyzerDiagnosticsAsync(TestContext.Current.CancellationToken);

        Assert.DoesNotContain(allDiagnostics, static diagnostic => string.Equals(diagnostic.Id, "AD0001", StringComparison.Ordinal));

        var unusedDiagnostics = allDiagnostics
            .Where(static diagnostic => string.Equals(diagnostic.Id, DiagnosticDescriptors.UnusedEventTypeId, StringComparison.Ordinal))
            .ToArray();

        var diagnostic = Assert.Single(unusedDiagnostics);
        Assert.Contains("'Valid'", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }
}
