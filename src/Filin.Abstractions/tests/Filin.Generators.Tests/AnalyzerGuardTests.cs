using System.Collections.Immutable;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Filin.Generators.Tests;

public sealed class AnalyzerGuardTests
{
    [Fact]
    public void Initialize_NullContext_ThrowsArgumentNullException()
    {
        foreach (var analyzer in CreateAnalyzers())
        {
            var exception = Assert.Throws<ArgumentNullException>(() => analyzer.Initialize(null!));

            Assert.Equal("context", exception.ParamName);
        }
    }

    [Fact]
    public async Task CompilationWithoutFilinReferences_ReportsNoDiagnostics()
    {
        var compilation = CSharpCompilation.Create(
            "Test",
            [CSharpSyntaxTree.ParseText("public sealed class Sample;", cancellationToken: TestContext.Current.CancellationToken)],
            [],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        foreach (var analyzer in CreateAnalyzers())
        {
            var diagnostics = await compilation
                .WithAnalyzers([analyzer])
                .GetAnalyzerDiagnosticsAsync(TestContext.Current.CancellationToken);

            Assert.DoesNotContain(diagnostics, static diagnostic => diagnostic.Id == "AD0001");
        }
    }

    [Fact]
    public async Task UnresolvedAttribute_DoesNotReportDiagnostics()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [Missing("course")]
            public sealed class Projector;
            """;

        foreach (var analyzer in CreateQueryTagAnalyzers())
        {
            var diagnostics = await AnalyzeAsync(source, analyzer);

            Assert.DoesNotContain(diagnostics, static diagnostic => diagnostic.Id == "AD0001");
            Assert.DoesNotContain(diagnostics, static diagnostic => diagnostic.Id.StartsWith("FILIN", StringComparison.Ordinal));
        }
    }

    [Fact]
    public async Task QueryTagAttributesOnMethod_AreIgnored()
    {
        const string source = """
            using Filin;

            namespace Sample;

            public static class Host
            {
                [QueryTags(1, "course")]
                [QueryTagParameters(1, "course")]
                public static void Method()
                {
                }
            }
            """;

        foreach (var analyzer in CreateQueryTagAnalyzers())
        {
            var diagnostics = await AnalyzeAsync(source, analyzer);

            Assert.DoesNotContain(diagnostics, static diagnostic => diagnostic.Id == "AD0001");
            Assert.DoesNotContain(diagnostics, static diagnostic => diagnostic.Id.StartsWith("FILIN", StringComparison.Ordinal));
        }
    }

    [Fact]
    public async Task NonConstantQueryIds_AreIgnoredByQueryTagAnalyzers()
    {
        const string source = """
            using Filin;

            namespace Sample;

            public sealed class QueryIds
            {
                public static readonly int Course = 1;
            }

            [QueryTags(QueryIds.Course, "course")]
            [QueryTagParameters(QueryIds.Course, "course")]
            public sealed class Projector;
            """;

        foreach (var analyzer in CreateQueryTagAnalyzers())
        {
            var diagnostics = await AnalyzeAsync(source, analyzer);

            Assert.DoesNotContain(diagnostics, static diagnostic => diagnostic.Id == "AD0001");
            Assert.DoesNotContain(diagnostics, static diagnostic => diagnostic.Id.StartsWith("FILIN", StringComparison.Ordinal));
        }
    }

    [Fact]
    public async Task QueryTagAttributesWithoutArgumentList_AreIgnored()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes]
            [QueryTags]
            [QueryTagParameters]
            public sealed class Projector;
            """;

        DiagnosticAnalyzer[] analyzers =
        [
            new QueryTagsAnalyzer(),
            new QueryTagParametersAnalyzer(),
            new InvalidTagNameAnalyzer(),
            new MissingQueryEventTypesAnalyzer(),
        ];

        foreach (var analyzer in analyzers)
        {
            var diagnostics = await AnalyzeAsync(source, analyzer);

            Assert.DoesNotContain(diagnostics, static diagnostic => diagnostic.Id == "AD0001");
            Assert.DoesNotContain(diagnostics, static diagnostic => diagnostic.Id.StartsWith("FILIN", StringComparison.Ordinal));
        }
    }

    [Fact]
    public async Task NullQueryTagValues_AreSkippedByUnmatchedAnalyzers()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("Known")]
            public sealed class Known;

            [QueryEventTypes(1, "Known")]
            [QueryTags(1, null)]
            [QueryTagParameters(1, null)]
            public sealed class Projector;
            """;

        Assert.Empty(await AnalyzeAsync(source, new QueryTagsAnalyzer(), DiagnosticDescriptors.UnmatchedQueryTagId));
        Assert.Empty(await AnalyzeAsync(source, new QueryTagParametersAnalyzer(), DiagnosticDescriptors.UnmatchedQueryTagParameterId));
    }

    [Fact]
    public async Task UnusedCommandQueryEventTagAnalyzer_IgnoresNonClassAndStructTypes()
    {
        const string source = """
            using Filin;

            namespace Sample;

            public interface IMarker;

            public delegate void Handler();

            public enum Mode
            {
                First,
            }
            """;

        Assert.Empty(await AnalyzeAsync(source, new UnusedCommandQueryEventTagAnalyzer(), DiagnosticDescriptors.UnusedCommandQueryEventTagId));
    }

    static DiagnosticAnalyzer[] CreateAnalyzers() =>
    [
        new DuplicateEventTypeAnalyzer(),
        new EventTypeDeclarationAnalyzer(),
        new InvalidProjectorNameAnalyzer(),
        new InvalidTagNameAnalyzer(),
        new MissingProjectorQueryEventTypesAnalyzer(),
        new MissingQueryEventTypesAnalyzer(),
        new ProjectorIdAttributeAnalyzer(),
        new QueryEventTypesAnalyzer(),
        new QueryTagParametersAnalyzer(),
        new QueryTagsAnalyzer(),
        new UnusedCommandQueryEventTagAnalyzer(),
        new UnusedEventTypeAnalyzer(),
        new DeciderAttributeAnalyzer(),
    ];

    static DiagnosticAnalyzer[] CreateQueryTagAnalyzers() =>
    [
        new MissingQueryEventTypesAnalyzer(),
        new QueryTagsAnalyzer(),
        new QueryTagParametersAnalyzer(),
    ];

    static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(
        string source,
        DiagnosticAnalyzer analyzer,
        string? diagnosticId = null)
    {
        var compilation = GeneratorHarness.CreateCompilation(source);
        var diagnostics = await compilation
            .WithAnalyzers([analyzer])
            .GetAnalyzerDiagnosticsAsync(TestContext.Current.CancellationToken);

        return diagnosticId is null
            ? diagnostics
            : [.. diagnostics.Where(diagnostic => string.Equals(diagnostic.Id, diagnosticId, StringComparison.Ordinal))];
    }
}
