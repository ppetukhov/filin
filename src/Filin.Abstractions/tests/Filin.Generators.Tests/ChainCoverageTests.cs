using Microsoft.CodeAnalysis;

namespace Filin.Generators.Tests;

public sealed class ChainCoverageTests
{
    const string MultipleCommandTagsSource = """
        using System;
        using Filin;

        namespace Sample;

        public sealed record CopyState;

        public sealed record LoanState
        {
            public CopyState? Copy { get; init; }
        }

        [Projector("CopyStateProjector")]
        [QueryEventTypes("CopyLent")]
        [QueryTagParameters("copy", "tenant")]
        public sealed partial class CopyStateProjector : IProjector<CopyState>
        {
            public static CopyState Project(DcbEventSequenced domainEvent) => new();
            public static CopyState Project(DcbEventSequenced domainEvent, CopyState state) => state;
        }

        [ChainedProjector("LoanStateProjector")]
        [ChainStage(1, typeof(CopyStateProjector), nameof(LoanState.Copy))]
        [ChainStageTag(1, "copy")]
        [ChainStageTag(1, "tenant")]
        public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
        """;

    const string MixedQueryIdsSource = """
        using System;
        using Filin;

        namespace Sample;

        public sealed record MemberState;

        public sealed record LoanState
        {
            public MemberState? Member { get; init; }
        }

        [Projector("MemberStateProjector")]
        [QueryEventTypes(0, "MemberSuspended")]
        [QueryTags(0, "tenant:1")]
        [QueryTagParameters(1, "member")]
        public sealed partial class MemberStateProjector : IProjector<MemberState>
        {
            public static MemberState Project(DcbEventSequenced domainEvent) => new();
            public static MemberState Project(DcbEventSequenced domainEvent, MemberState state) => state;
        }

        [ChainedProjector("LoanStateProjector")]
        [ChainStage(1, typeof(MemberStateProjector), nameof(LoanState.Member))]
        [ChainStageTag(1, "member")]
        public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
        """;

    const string StructStageSourceTemplate = """
        using System;
        using Filin;

        namespace Sample;

        public struct CopyValueState
        {
            public string? BorrowerId { get; init; }
        }

        public sealed record MemberState
        {
            public bool IsSuspended { get; init; }
        }

        public sealed record LoanState
        {
            public __COPY_TYPE__ Copy { get; init; }
            public MemberState? Member { get; init; }
        }

        [Projector("CopyValueStateProjector")]
        [QueryEventTypes("CopyLent")]
        [QueryTagParameters("copy")]
        public sealed partial class CopyValueStateProjector : IProjector<CopyValueState>
        {
            public static CopyValueState Project(DcbEventSequenced domainEvent) => new() { BorrowerId = "from-event" };
            public static CopyValueState Project(DcbEventSequenced domainEvent, CopyValueState state) => state;
        }

        [Projector("MemberStateProjector")]
        [QueryEventTypes("MemberSuspended")]
        [QueryTagParameters("member")]
        public sealed partial class MemberStateProjector : IProjector<MemberState>
        {
            public static MemberState Project(DcbEventSequenced domainEvent) => new() { IsSuspended = true };
            public static MemberState Project(DcbEventSequenced domainEvent, MemberState state) => state;
        }

        [ChainedProjector("LoanStateProjector")]
        [ChainStage(1, typeof(CopyValueStateProjector), nameof(LoanState.Copy))]
        [ChainStageTag(1, "copy")]
        [ChainStage(2, typeof(MemberStateProjector), nameof(LoanState.Member))]
        [ChainStageTag(2, "member", FromStage = 1, FromState = nameof(CopyValueState.BorrowerId))]
        public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
        """;

    const string StageWithoutQueryAttributesSource = """
        using System;
        using Filin;

        namespace Sample;

        public sealed record CopyState;

        public sealed record LoanState
        {
            public CopyState? Copy { get; init; }
        }

        [Projector("CopyStateProjector")]
        public sealed partial class CopyStateProjector : IProjector<CopyState>
        {
            public static CopyState Project(DcbEventSequenced domainEvent) => new();
            public static CopyState Project(DcbEventSequenced domainEvent, CopyState state) => state;
        }

        [ChainedProjector("LoanStateProjector")]
        [ChainStage(1, typeof(CopyStateProjector), nameof(LoanState.Copy))]
        public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
        """;

    const string SingleStageSourceTemplate = """
        using System;
        using Filin;

        namespace Sample;

        public sealed record CopyState;

        public sealed record LoanState
        {
            public CopyState? Copy { get; init; }
        }

        [Projector("CopyStateProjector")]
        [QueryEventTypes("CopyLent")]
        [QueryTagParameters("copy")]
        public sealed partial class CopyStateProjector : IProjector<CopyState>
        {
            public static CopyState Project(DcbEventSequenced domainEvent) => new();
            public static CopyState Project(DcbEventSequenced domainEvent, CopyState state) => state;
        }

        [ChainedProjector("LoanStateProjector"__VERSION__)]
        [ChainStage(1, typeof(CopyStateProjector), nameof(LoanState.Copy))]
        [ChainStageTag(1, "copy")]
        public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
        """;

    [Fact]
    public void Chain_MultipleCommandTags_SortsProjectionParametersAndCombinesConditions()
    {
        var result = GeneratorTestHelper.RunAndAssertCompiles(MultipleCommandTagsSource);
        var chains = FindChainSource(result);

        Assert.Contains("(\"copy\", \"copy\"), (\"tenant\", \"tenant\")", chains.Text, StringComparison.Ordinal);
        Assert.Contains("chainValues0.Count > 0 && chainValues1.Count > 0", chains.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Chain_MixedQueryIdsAndEmptyTagParameterItems_GeneratesWildcardAndFixedTags()
    {
        var result = GeneratorTestHelper.RunAndAssertCompiles(MixedQueryIdsSource);
        var chains = FindChainSource(result);

        Assert.Contains("tenant:1", chains.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("is not handled by chained projector", chains.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Chain_DerivedFromNonNullableStructState_UsesDirectValuePath()
    {
        var source = StructStageSourceTemplate.Replace("__COPY_TYPE__", "CopyValueState", StringComparison.Ordinal);
        var result = GeneratorTestHelper.RunAndAssertCompiles(source);
        var chains = FindChainSource(result);

        Assert.Contains("var chainSource0 = state.Copy;", chains.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Chain_DerivedFromNullableStructState_UsesNullCheckedPath()
    {
        var source = StructStageSourceTemplate.Replace("__COPY_TYPE__", "CopyValueState?", StringComparison.Ordinal);
        var result = GeneratorTestHelper.RunAndAssertCompiles(source);
        var chains = FindChainSource(result);

        Assert.Contains("if (state.Copy is { } chainSource0)", chains.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Chain_StageWithoutQueryAttributes_GeneratesUnhandledEventThrow()
    {
        var result = GeneratorHarness.Run(StageWithoutQueryAttributesSource);
        var chains = FindChainSource(result);

        Assert.Contains("is not handled by chained projector", chains.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Chain_VersionedDescriptor_UsesVersionedProjectorId()
    {
        var source = SingleStageSourceTemplate.Replace("__VERSION__", ", 2", StringComparison.Ordinal);
        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        Assert.Contains(result.Sources, static generated =>
            generated.Text.Contains("\"LoanStateProjector@2\"", StringComparison.Ordinal));
    }

    [Fact]
    public void Chain_RecordDescriptorWithoutStages_ReportsFil206()
    {
        const string source = """
            using Filin;

            namespace Sample;

            public sealed record LoanState;

            [ChainedProjector("LoanProjector")]
            public sealed partial record LoanProjector : IChainedProjector<LoanState>;
            """;
        var result = GeneratorHarness.Run(source);

        Assert.Contains(result.Diagnostics, static diagnostic => diagnostic.Id == DiagnosticDescriptors.InvalidChainedProjectorId);
    }

    [Theory]
    [InlineData("[ChainedProjector(\"Broken\")] public enum BrokenEnum { First }")]
    [InlineData("[ChainedProjector(\"Broken\")] public sealed partial record struct BrokenRecord : IChainedProjector<LoanState>;")]
    public void Chain_UnsupportedDescriptorSyntax_IsIgnored(string declaration)
    {
        var source = """
            using Filin;

            namespace Sample;

            public sealed record LoanState;

            __DECLARATION__
            """.Replace("__DECLARATION__", declaration, StringComparison.Ordinal);
        var result = GeneratorHarness.Run(source);

        Assert.DoesNotContain(result.Sources, static generated => generated.HintName == "Chains.g.cs");
    }

    [Fact]
    public void Chain_EmptyDescriptorName_ProducesNoChainSource()
    {
        var source = SingleStageSourceTemplate.Replace("__VERSION__", string.Empty, StringComparison.Ordinal);
        source = source.Replace("[ChainedProjector(\"LoanStateProjector\")]", "[ChainedProjector(\"\")]", StringComparison.Ordinal);
        var result = GeneratorHarness.Run(source);

        Assert.DoesNotContain(result.Sources, static generated => generated.HintName == "Chains.g.cs");
    }

    static GeneratedSource FindChainSource(GeneratorRunResult result) =>
        Assert.Single(result.Sources, static generated => generated.HintName == "Chains.g.cs");
}
