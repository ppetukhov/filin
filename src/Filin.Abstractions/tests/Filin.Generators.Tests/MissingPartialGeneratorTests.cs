using System.Globalization;

using Microsoft.CodeAnalysis;

namespace Filin.Generators.Tests;

public sealed class MissingPartialGeneratorTests
{
    [Theory]
    [InlineData("[QueryEventTypes(\"CourseCreated\")]", "[QueryEventTypes]")]
    [InlineData("[QueryTags(\"course\")]", "[QueryTags]")]
    [InlineData("[QueryTagParameters(\"course\")]", "[QueryTagParameters]")]
    public void QueryAttribute_NonPartial_ReportsDiagnosticAndDoesNotGenerate(
        string attribute,
        string expectedReason)
    {
        var source = $$"""
            using Filin;

            namespace Sample.Queries;

            {{attribute}}
            public sealed class NonPartialQuery;
            """;

        var result = GeneratorHarness.Run(source);

        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal("FILIN101", diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Warning, diagnostic.Severity);
        Assert.Contains(expectedReason, diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.Empty(result.Sources);
        Assert.Empty(result.CompilationErrors);
    }

    [Fact]
    public void QueryAttributes_NonPartial_ListsAllReasons()
    {
        const string source = """
            using Filin;

            namespace Sample.Queries;

            [QueryEventTypes("CourseCreated")]
            [QueryTagParameters("course")]
            public sealed class NonPartialQuery;
            """;

        var result = GeneratorHarness.Run(source);

        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal("FILIN101", diagnostic.Id);
        Assert.Contains("[QueryEventTypes], [QueryTagParameters]", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.Empty(result.Sources);
    }

    [Fact]
    public void QueryAttributes_InvalidValuesOnly_NonPartial_ReportsNoDiagnosticAndDoesNotGenerate()
    {
        const string source = """
            using Filin;

            namespace Sample.Queries;

            [QueryEventTypes("   ")]
            [QueryTags("")]
            [QueryTagParameters("  ")]
            public sealed class NonPartialQuery;
            """;

        var result = GeneratorHarness.Run(source);

        Assert.Empty(result.Diagnostics);
        Assert.Empty(result.Sources);
        Assert.Empty(result.CompilationErrors);
    }

    [Fact]
    public void QueryAttribute_NestedPartialTypeInNonPartialOuter_ReportsDiagnosticAndDoesNotGenerate()
    {
        const string source = """
            using Filin;

            namespace Sample.Queries;

            public sealed class Outer
            {
                [QueryEventTypes("CourseCreated")]
                public sealed partial class Inner;
            }
            """;

        var result = GeneratorHarness.Run(source);

        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal("FILIN101", diagnostic.Id);
        Assert.Contains("Outer.Inner", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.Contains("[QueryEventTypes]", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.Empty(result.Sources);
        Assert.Empty(result.CompilationErrors);
    }

    [Fact]
    public void QueryAttribute_NestedPartialTypes_GeneratesWithoutDiagnostic()
    {
        const string source = """
            using Filin;

            namespace Sample.Queries;

            public sealed partial class Outer
            {
                [QueryEventTypes("CourseCreated")]
                public sealed partial class Inner;
            }
            """;

        var result = GeneratorHarness.Run(source);

        Assert.Empty(result.Diagnostics);
        Assert.NotEmpty(result.Sources);
    }

    [Fact]
    public void ProjectorId_NonPartialProjector_ReportsDiagnosticAndDoesNotGenerate()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample.Projectors;

            [Projector("some-projector")]
            public sealed class NonPartialProjector : IProjector<ProjectorState>
            {
                public static ProjectorId ProjectorId => new("some-projector");
                public static bool InMemoryOnly => false;
                public static ProjectionId GetProjectionId(Tags tags) => throw new NotImplementedException();
                public static DcbQuery GetQuery(Tags tags) => throw new NotImplementedException();
                public static ProjectorState Project(DcbEventSequenced domainEvent, ProjectorState state) => throw new NotImplementedException();
                public static ProjectorState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
            }

            public sealed record ProjectorState;
            """;

        var result = GeneratorHarness.Run(source);

        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal("FILIN101", diagnostic.Id);
        Assert.Contains("[Projector]", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.Empty(result.Sources);
        Assert.Empty(result.CompilationErrors);
    }

    [Fact]
    public void ChainedProjectorId_NonPartialChainedProjector_ReportsDiagnosticWithChainedReason()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample.Chains;

            public sealed record LoanState
            {
                public CopyState? Copy { get; init; }
            }

            public sealed record CopyState
            {
                public string? BorrowerId { get; init; }
            }

            [Projector("copy-stage")]
            [QueryEventTypes("CopyLent")]
            [QueryTagParameters("copy")]
            public sealed partial class CopyStageProjector : IProjector<CopyState>
            {
                public static CopyState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
                public static CopyState Project(DcbEventSequenced domainEvent, CopyState state) => throw new NotImplementedException();
            }

            [ChainedProjector("loan-chain")]
            [ChainStage(1, typeof(CopyStageProjector), nameof(LoanState.Copy))]
            [ChainStageTag(1, "copy")]
            public sealed class NonPartialChainedProjector : IChainedProjector<LoanState>
            {
                public static ProjectorId ProjectorId => new("loan-chain");
                public static bool InMemoryOnly => true;
                public static ProjectionId GetProjectionId(Tags tags) => throw new NotImplementedException();
                public static DcbQuery GetQuery(Tags tags) => throw new NotImplementedException();
                public static LoanState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
                public static LoanState Project(DcbEventSequenced domainEvent, LoanState state) => throw new NotImplementedException();
            }
            """;

        var result = GeneratorHarness.Run(source);

        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal("FILIN101", diagnostic.Id);
        Assert.Contains("[ChainedProjector]", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.Empty(result.CompilationErrors);
    }

    [Fact]
    public void ICommand_NestedPartialTypeInNonPartialOuter_ReportsDiagnosticAndDoesNotGenerate()
    {
        const string source = """
            using Filin;

            namespace Sample.Tags;

            public sealed class Outer
            {
                public sealed partial record Inner : ICommand<object>;
            }
            """;

        var result = GeneratorHarness.Run(source);

        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal("FILIN101", diagnostic.Id);
        Assert.Contains("Outer.Inner", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.Contains("IWithQueryTags", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.Empty(result.Sources);
    }
}
