using System.Collections.Immutable;
using System.Globalization;

using Microsoft.CodeAnalysis;

namespace Filin.Generators.Tests;

public sealed class ChainDescriptorParserTests
{
    const string StageProjectors = """
        using System;
        using System.Collections.Generic;
        using System.Collections.Immutable;
        using Filin;

        namespace Sample;

        public sealed record CopyState
        {
            public string? BorrowerId { get; init; }
            public string? BookId { get; init; }
            public List<string>? BookIds { get; init; }
            public List<List<string>>? NestedBookIds { get; init; }
            public object? Unsupported { get; init; }
            public int RenewalCount { get; init; }
            public string[]? Names { get; init; }
            public int[,]? Matrix { get; init; }
            public object[]? Objects { get; init; }
            public int? Count { get; init; }
            public int?[]? Counts { get; init; }
            public long Scalar { get; init; }
            public string Name { get; init; } = string.Empty;
            public IEnumerable<string>? Enumerable { get; init; }
            public ImmutableArray<string> Immutable { get; init; } = [];
            public ImmutableArray<int> ImmutableInts { get; init; } = [];
            public System.Collections.IEnumerable? NonGenericEnumerable { get; init; }
            public DayOfWeek Day { get; init; }
            public List<int>? Ints { get; init; }
            public List<int?>? NullableInts { get; init; }
            public List<string?>? NullableStrings { get; init; }
            public Dictionary<string, string>? Map { get; init; }
            public GenericBookState<string>? GenericScalar { get; init; }
            public Action? Callback { get; init; }
            public object? ObjectValue { get; init; }
            public IComparable? Comparable { get; init; }
            public Nested.ImmutableArray<string>? NestedImmutable { get; init; }
            public string[][]? Jagged { get; init; }
            public ImmutableArray<int>? NullableImmutable { get; init; }
            public ImmutableArray<int>?[]? NullableImmutableElements { get; init; }
            public GenericStruct<int>?[]? NullableGenericElements { get; init; }
            public Action?[]? ActionArray { get; init; }
            public IComparable?[]? ComparableArray { get; init; }
            public dynamic?[]? DynamicArray { get; init; }
        }

        public sealed class GenericBookState<T>;

        public struct GenericStruct<T>
        {
        }

        public static class Nested
        {
            public sealed class ImmutableArray<T> : List<T>
            {
            }
        }

        public abstract record AbstractLoanState
        {
            public CopyState? Copy { get; init; }
        }

        public sealed record MemberState
        {
            public bool IsSuspended { get; init; }
        }

        public sealed record BookState
        {
            public bool HasReservations { get; init; }
        }

        public sealed record LoanState
        {
            public CopyState? Copy { get; init; }
            public MemberState? Member { get; init; }
            public BookState? Book { get; init; }

            public CopyState? ReadOnlyCopy { get; }
        }

        public sealed record NoDefaultConstructorState
        {
            public NoDefaultConstructorState(CopyState? copy)
            {
                Copy = copy;
            }

            public CopyState? Copy { get; init; }
        }

        [Projector("CopyStateProjector")]
        [QueryEventTypes("CopyLent")]
        [QueryTagParameters("copy")]
        public sealed partial class CopyStateProjector : IProjector<CopyState>
        {
            public static CopyState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
            public static CopyState Project(DcbEventSequenced domainEvent, CopyState state) => throw new NotImplementedException();
        }

        [Projector("MemberStateProjector")]
        [QueryEventTypes("MemberSuspended")]
        [QueryTagParameters("member")]
        public sealed partial class MemberStateProjector : IProjector<MemberState>
        {
            public static MemberState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
            public static MemberState Project(DcbEventSequenced domainEvent, MemberState state) => throw new NotImplementedException();
        }

        [Projector("BookStateProjector")]
        [QueryEventTypes("BookReserved")]
        [QueryTagParameters("book")]
        public sealed partial class BookStateProjector : IProjector<BookState>
        {
            public static BookState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
            public static BookState Project(DcbEventSequenced domainEvent, BookState state) => throw new NotImplementedException();
        }

        [Projector("NotAProjector")]
        public sealed class NotAProjector;
        """;

    const string ValidDescriptor = """
        [ChainedProjector("LoanStateProjector")]
        [ChainStage(1, typeof(CopyStateProjector), nameof(LoanState.Copy))]
        [ChainStageTag(1, "copy")]
        [ChainStage(2, typeof(MemberStateProjector), nameof(LoanState.Member))]
        [ChainStageTag(2, "member", FromStage = 1, FromState = nameof(CopyState.BorrowerId))]
        [ChainStage(3, typeof(BookStateProjector), nameof(LoanState.Book))]
        [ChainStageTag(3, "book", FromStage = 1, FromState = nameof(CopyState.BookId))]
        public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
        """;

    [Fact]
    public void ValidChain_ProducesNoChainDiagnostics()
    {
        var result = Run(StageProjectors + "\n" + ValidDescriptor);

        Assert.DoesNotContain(result.Diagnostics, static diagnostic => diagnostic.Id is "FILIN206" or "FILIN207" or "FILIN208");
    }

    [Fact]
    public void ValidCollectionFanOut_SingleParameterItem_ProducesNoDiagnostics()
    {
        const string descriptor = """
            [ChainedProjector("LoanStateProjector")]
            [ChainStage(1, typeof(CopyStateProjector), nameof(LoanState.Copy))]
            [ChainStageTag(1, "copy")]
            [ChainStage(2, typeof(MemberStateProjector), nameof(LoanState.Member))]
            [ChainStageTag(2, "member", FromStage = 1, FromState = nameof(CopyState.BookIds))]
            public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
            """;
        var result = Run(StageProjectors + "\n" + descriptor);

        Assert.DoesNotContain(result.Diagnostics, static diagnostic => diagnostic.Id is "FILIN206" or "FILIN207" or "FILIN208");
    }

    [Fact]
    public void DescriptorWithoutChainedProjectorInterface_ReportsFil206()
    {
        const string descriptor = """
            [ChainedProjector("Broken")]
            public sealed partial class BrokenProjector;
            """;
        var source = StageProjectors + "\n" + descriptor;

        var diagnostic = Assert.Single(GetChainDiagnostics(Run(source)));

        Assert.Equal(DiagnosticDescriptors.InvalidChainedProjectorId, diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Warning, diagnostic.Severity);
        Assert.Equal("Design", diagnostic.Descriptor.Category);
        Assert.Contains("Sample.BrokenProjector", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.Equal(LineOf(source, "[ChainedProjector(\"Broken\")]"), diagnostic.Location.GetLineSpan().StartLinePosition.Line);
    }

    [Fact]
    public void DescriptorWithoutChainStages_ReportsFil206()
    {
        const string descriptor = """
            [ChainedProjector("LoanStateProjector")]
            public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
            """;

        var diagnostic = Assert.Single(GetChainDiagnostics(Run(StageProjectors + "\n" + descriptor)));

        Assert.Equal(DiagnosticDescriptors.InvalidChainedProjectorId, diagnostic.Id);
        Assert.Contains("Sample.LoanStateProjector", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public void StageIdsNotContiguous_ReportsFil206AtStageArgument()
    {
        const string descriptor = """
            [ChainedProjector("LoanStateProjector")]
            [ChainStage(1, typeof(CopyStateProjector), nameof(LoanState.Copy))]
            [ChainStageTag(1, "copy")]
            [ChainStage(3, typeof(MemberStateProjector), nameof(LoanState.Member))]
            [ChainStageTag(3, "member", FromStage = 1, FromState = nameof(CopyState.BorrowerId))]
            public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
            """;
        var source = StageProjectors + "\n" + descriptor;

        var diagnostic = Assert.Single(GetChainDiagnostics(Run(source)), item => item.Id == DiagnosticDescriptors.InvalidChainedProjectorId);

        Assert.Contains("stage 3", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        AssertLocationLine(source, diagnostic, "[ChainStage(3, typeof(MemberStateProjector)");
    }

    [Fact]
    public void StageProjectorWithoutIProjector_ReportsFil206AtProjectorTypeArgument()
    {
        const string descriptor = """
            [ChainedProjector("LoanStateProjector")]
            [ChainStage(1, typeof(NotAProjector), nameof(LoanState.Copy))]
            [ChainStageTag(1, "copy")]
            public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
            """;
        var source = StageProjectors + "\n" + descriptor;

        var diagnostic = Assert.Single(GetChainDiagnostics(Run(source)));

        Assert.Equal(DiagnosticDescriptors.InvalidChainedProjectorId, diagnostic.Id);
        Assert.Contains("NotAProjector", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        AssertLocationLine(source, diagnostic, "typeof(NotAProjector)");
    }

    [Fact]
    public void CompositeStateStruct_ReportsFil206()
    {
        const string streamState = """

            public readonly record struct StructLoanState
            {
                public CopyState? Copy { get; init; }
            }
            """;
        const string descriptor = """
            [ChainedProjector("StructLoanProjector")]
            [ChainStage(1, typeof(CopyStateProjector), nameof(StructLoanState.Copy))]
            [ChainStageTag(1, "copy")]
            public sealed partial class StructLoanProjector : IChainedProjector<StructLoanState>;
            """;
        var source = StageProjectors + streamState + "\n" + descriptor;

        var diagnostic = Assert.Single(GetChainDiagnostics(Run(source)));

        Assert.Equal(DiagnosticDescriptors.InvalidChainedProjectorId, diagnostic.Id);
        Assert.Contains("StructLoanState", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        AssertLocationLine(source, diagnostic, "public readonly record struct StructLoanState");
    }

    [Fact]
    public void CompositeStateWithoutParameterlessConstructor_ReportsFil206()
    {
        const string descriptor = """
            [ChainedProjector("NoDefaultProjector")]
            [ChainStage(1, typeof(CopyStateProjector), nameof(NoDefaultConstructorState.Copy))]
            [ChainStageTag(1, "copy")]
            public sealed partial class NoDefaultProjector : IChainedProjector<NoDefaultConstructorState>;
            """;
        var source = StageProjectors + "\n" + descriptor;

        var diagnostic = Assert.Single(GetChainDiagnostics(Run(source)));

        Assert.Equal(DiagnosticDescriptors.InvalidChainedProjectorId, diagnostic.Id);
        Assert.Contains("NoDefaultConstructorState", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("\"Missing\"", "Missing")]
    [InlineData("nameof(LoanState.ReadOnlyCopy)", "ReadOnlyCopy")]
    public void InvalidCompositeStateProperty_ReportsFil206AtPropertyArgument(string propertyExpression, string needle)
    {
        var descriptor = """
            [ChainedProjector("LoanStateProjector")]
            [ChainStage(1, typeof(CopyStateProjector), __PROPERTY__)]
            [ChainStageTag(1, "copy")]
            public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
            """.Replace("__PROPERTY__", propertyExpression, StringComparison.Ordinal);
        var source = StageProjectors + "\n" + descriptor;

        var diagnostic = Assert.Single(GetChainDiagnostics(Run(source)));

        Assert.Equal(DiagnosticDescriptors.InvalidChainedProjectorId, diagnostic.Id);
        Assert.Contains(needle, diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        AssertLocationLine(source, diagnostic, propertyExpression);
    }

    [Fact]
    public void CompositeStatePropertyTypeMismatch_ReportsFil206AtPropertyArgument()
    {
        const string descriptor = """
            [ChainedProjector("LoanStateProjector")]
            [ChainStage(1, typeof(MemberStateProjector), nameof(LoanState.Copy))]
            [ChainStageTag(1, "member")]
            public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
            """;
        var source = StageProjectors + "\n" + descriptor;

        var diagnostic = Assert.Single(GetChainDiagnostics(Run(source)));

        Assert.Equal(DiagnosticDescriptors.InvalidChainedProjectorId, diagnostic.Id);
        Assert.Contains("LoanState.Copy", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        AssertLocationLine(source, diagnostic, "nameof(LoanState.Copy)");
    }

    [Fact]
    public void MissingStageTagSource_ReportsFil207AtStageAttribute()
    {
        const string descriptor = """
            [ChainedProjector("LoanStateProjector")]
            [ChainStage(1, typeof(CopyStateProjector), nameof(LoanState.Copy))]
            [ChainStageTag(1, "copy")]
            [ChainStage(2, typeof(MemberStateProjector), nameof(LoanState.Member))]
            public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
            """;
        var source = StageProjectors + "\n" + descriptor;

        var diagnostic = Assert.Single(GetChainDiagnostics(Run(source)));

        Assert.Equal(DiagnosticDescriptors.InvalidChainStageTagId, diagnostic.Id);
        Assert.Equal("Design", diagnostic.Descriptor.Category);
        Assert.Contains("Sample.LoanStateProjector", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.Contains("'2'", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.Contains("'member'", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        AssertLocationLine(source, diagnostic, "[ChainStage(2, typeof(MemberStateProjector)");
    }

    [Fact]
    public void UnknownStageInChainStageTag_ReportsFil207AtStageArgument()
    {
        const string descriptor = """
            [ChainedProjector("LoanStateProjector")]
            [ChainStage(1, typeof(CopyStateProjector), nameof(LoanState.Copy))]
            [ChainStageTag(1, "copy")]
            [ChainStageTag(4, "member")]
            public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
            """;
        var source = StageProjectors + "\n" + descriptor;

        var diagnostic = Assert.Single(GetChainDiagnostics(Run(source)));

        Assert.Equal(DiagnosticDescriptors.InvalidChainStageTagId, diagnostic.Id);
        Assert.Contains("'4'", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        AssertLocationLine(source, diagnostic, "[ChainStageTag(4, \"member\")]");
    }

    [Fact]
    public void UnknownTagParameterInChainStageTag_ReportsFil207AtTagArgument()
    {
        const string descriptor = """
            [ChainedProjector("LoanStateProjector")]
            [ChainStage(1, typeof(CopyStateProjector), nameof(LoanState.Copy))]
            [ChainStageTag(1, "copy")]
            [ChainStage(2, typeof(MemberStateProjector), nameof(LoanState.Member))]
            [ChainStageTag(2, "member", FromStage = 1, FromState = nameof(CopyState.BorrowerId))]
            [ChainStageTag(2, "unknown")]
            public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
            """;
        var source = StageProjectors + "\n" + descriptor;

        var diagnostic = Assert.Single(GetChainDiagnostics(Run(source)), item => item.Id == DiagnosticDescriptors.InvalidChainStageTagId);

        Assert.Contains("unknown", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        AssertLocationLine(source, diagnostic, "\"unknown\"");
    }

    [Fact]
    public void FromStageNotEarlier_ReportsFil207AtFromStageArgument()
    {
        const string descriptor = """
            [ChainedProjector("LoanStateProjector")]
            [ChainStage(1, typeof(CopyStateProjector), nameof(LoanState.Copy))]
            [ChainStageTag(1, "copy")]
            [ChainStage(2, typeof(MemberStateProjector), nameof(LoanState.Member))]
            [ChainStageTag(2, "member", FromStage = 3, FromState = nameof(CopyState.BorrowerId))]
            [ChainStage(3, typeof(BookStateProjector), nameof(LoanState.Book))]
            [ChainStageTag(3, "book", FromStage = 1, FromState = nameof(CopyState.BookId))]
            public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
            """;
        var source = StageProjectors + "\n" + descriptor;

        var diagnostic = Assert.Single(GetChainDiagnostics(Run(source)));

        Assert.Equal(DiagnosticDescriptors.InvalidChainStageTagId, diagnostic.Id);
        AssertLocationLine(source, diagnostic, "FromStage = 3");
    }

    [Fact]
    public void FromStateMissingProperty_ReportsFil207AtFromStateArgument()
    {
        const string descriptor = """
            [ChainedProjector("LoanStateProjector")]
            [ChainStage(1, typeof(CopyStateProjector), nameof(LoanState.Copy))]
            [ChainStageTag(1, "copy")]
            [ChainStage(2, typeof(MemberStateProjector), nameof(LoanState.Member))]
            [ChainStageTag(2, "member", FromStage = 1, FromState = nameof(CopyState.Missing))]
            public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
            """;
        var source = StageProjectors + "\n" + descriptor;

        var diagnostic = Assert.Single(GetChainDiagnostics(Run(source)));

        Assert.Equal(DiagnosticDescriptors.InvalidChainStageTagId, diagnostic.Id);
        AssertLocationLine(source, diagnostic, "FromState = nameof(CopyState.Missing)");
    }

    [Theory]
    [InlineData("nameof(CopyState.Unsupported)")]
    [InlineData("nameof(CopyState.NestedBookIds)")]
    public void FromStateUnsupportedType_ReportsFil207AtFromStateArgument(string fromStateExpression)
    {
        var descriptor = """
            [ChainedProjector("LoanStateProjector")]
            [ChainStage(1, typeof(CopyStateProjector), nameof(LoanState.Copy))]
            [ChainStageTag(1, "copy")]
            [ChainStage(2, typeof(MemberStateProjector), nameof(LoanState.Member))]
            [ChainStageTag(2, "member", FromStage = 1, FromState = __FROMSTATE__)]
            public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
            """.Replace("__FROMSTATE__", fromStateExpression, StringComparison.Ordinal);
        var source = StageProjectors + "\n" + descriptor;

        var diagnostic = Assert.Single(GetChainDiagnostics(Run(source)));

        Assert.Equal(DiagnosticDescriptors.InvalidChainStageTagId, diagnostic.Id);
        AssertLocationLine(source, diagnostic, "FromState = " + fromStateExpression);
    }

    [Fact]
    public void FromAndFromStateTogether_ReportsFil207AtFromArgument()
    {
        const string descriptor = """
            [ChainedProjector("LoanStateProjector")]
            [ChainStage(1, typeof(CopyStateProjector), nameof(LoanState.Copy))]
            [ChainStageTag(1, "copy")]
            [ChainStage(2, typeof(MemberStateProjector), nameof(LoanState.Member))]
            [ChainStageTag(2, "member", FromStage = 1, FromState = nameof(CopyState.BorrowerId), From = "member")]
            public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
            """;
        var source = StageProjectors + "\n" + descriptor;

        var diagnostic = Assert.Single(GetChainDiagnostics(Run(source)));

        Assert.Equal(DiagnosticDescriptors.InvalidChainStageTagId, diagnostic.Id);
        AssertLocationLine(source, diagnostic, "From = \"member\"");
    }

    [Fact]
    public void FromStateWithoutFromStage_ReportsFil207AtFromStateArgument()
    {
        const string descriptor = """
            [ChainedProjector("LoanStateProjector")]
            [ChainStage(1, typeof(CopyStateProjector), nameof(LoanState.Copy))]
            [ChainStageTag(1, "copy")]
            [ChainStage(2, typeof(MemberStateProjector), nameof(LoanState.Member))]
            [ChainStageTag(2, "member", FromState = nameof(CopyState.BorrowerId))]
            public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
            """;
        var source = StageProjectors + "\n" + descriptor;

        var diagnostic = Assert.Single(GetChainDiagnostics(Run(source)));

        Assert.Equal(DiagnosticDescriptors.InvalidChainStageTagId, diagnostic.Id);
        AssertLocationLine(source, diagnostic, "FromState = nameof(CopyState.BorrowerId)");
    }

    [Fact]
    public void FromStageWithoutFromState_ReportsFil207AtFromStageArgument()
    {
        const string descriptor = """
            [ChainedProjector("LoanStateProjector")]
            [ChainStage(1, typeof(CopyStateProjector), nameof(LoanState.Copy))]
            [ChainStageTag(1, "copy")]
            [ChainStage(2, typeof(MemberStateProjector), nameof(LoanState.Member))]
            [ChainStageTag(2, "member", FromStage = 1)]
            public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
            """;
        var source = StageProjectors + "\n" + descriptor;

        var diagnostic = Assert.Single(GetChainDiagnostics(Run(source)));

        Assert.Equal(DiagnosticDescriptors.InvalidChainStageTagId, diagnostic.Id);
        AssertLocationLine(source, diagnostic, "FromStage = 1");
    }

    [Fact]
    public void CollectionFanOutInMultiParameterQueryItem_ReportsFil207AtFromStateArgument()
    {
        const string multiParameterProjector = """
            [Projector("MemberStateProjector")]
            [QueryEventTypes("MemberSuspended")]
            [QueryTagParameters("member", "tenant")]
            public sealed partial class MemberStateProjector : IProjector<MemberState>
            {
                public static MemberState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
                public static MemberState Project(DcbEventSequenced domainEvent, MemberState state) => throw new NotImplementedException();
            }
            """;
        var projectors = ReplaceProjector(StageProjectors, "MemberStateProjector", multiParameterProjector);
        const string descriptor = """
            [ChainedProjector("LoanStateProjector")]
            [ChainStage(1, typeof(CopyStateProjector), nameof(LoanState.Copy))]
            [ChainStageTag(1, "copy")]
            [ChainStage(2, typeof(MemberStateProjector), nameof(LoanState.Member))]
            [ChainStageTag(2, "member", FromStage = 1, FromState = nameof(CopyState.BookIds))]
            [ChainStageTag(2, "tenant")]
            public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
            """;
        var source = projectors + "\n" + descriptor;

        var diagnostic = Assert.Single(GetChainDiagnostics(Run(source)));

        Assert.Equal(DiagnosticDescriptors.InvalidChainStageTagId, diagnostic.Id);
        AssertLocationLine(source, diagnostic, "FromState = nameof(CopyState.BookIds)");
    }

    [Fact]
    public void DuplicateEventTypeAcrossStages_ReportsFil208AtLaterStage()
    {
        const string duplicateProjector = """
            [Projector("MemberStateProjector")]
            [QueryEventTypes("CopyLent")]
            [QueryTagParameters("member")]
            public sealed partial class MemberStateProjector : IProjector<MemberState>
            {
                public static MemberState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
                public static MemberState Project(DcbEventSequenced domainEvent, MemberState state) => throw new NotImplementedException();
            }
            """;
        var projectors = ReplaceProjector(StageProjectors, "MemberStateProjector", duplicateProjector);
        var source = projectors + "\n" + ValidDescriptor;

        var diagnostic = Assert.Single(GetChainDiagnostics(Run(source)));

        Assert.Equal(DiagnosticDescriptors.DuplicateChainStageEventTypeId, diagnostic.Id);
        Assert.Equal("Design", diagnostic.Descriptor.Category);
        Assert.Contains("'CopyLent'", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.Contains("'1'", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.Contains("'2'", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        AssertLocationLine(source, diagnostic, "[ChainStage(2, typeof(MemberStateProjector)");
    }

    [Fact]
    public void WildcardStageWithAnotherStage_ReportsFil208()
    {
        const string wildcardProjector = """
            [Projector("MemberStateProjector")]
            [QueryEventTypes]
            [QueryTagParameters("member")]
            public sealed partial class MemberStateProjector : IProjector<MemberState>
            {
                public static MemberState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
                public static MemberState Project(DcbEventSequenced domainEvent, MemberState state) => throw new NotImplementedException();
            }
            """;
        var projectors = ReplaceProjector(StageProjectors, "MemberStateProjector", wildcardProjector);
        var source = projectors + "\n" + ValidDescriptor;

        var diagnostics = GetChainDiagnostics(Run(source));

        Assert.Contains(diagnostics, static diagnostic => diagnostic.Id == DiagnosticDescriptors.DuplicateChainStageEventTypeId);
    }

    [Theory]
    [InlineData("nameof(CopyState.Names)")]
    [InlineData("nameof(CopyState.Count)")]
    [InlineData("nameof(CopyState.Counts)")]
    [InlineData("nameof(CopyState.Scalar)")]
    [InlineData("nameof(CopyState.Name)")]
    [InlineData("nameof(CopyState.Enumerable)")]
    [InlineData("nameof(CopyState.Immutable)")]
    [InlineData("nameof(CopyState.ImmutableInts)")]
    [InlineData("nameof(CopyState.Day)")]
    [InlineData("nameof(CopyState.Ints)")]
    [InlineData("nameof(CopyState.NullableInts)")]
    [InlineData("nameof(CopyState.NullableStrings)")]
    [InlineData("nameof(CopyState.NestedImmutable)")]
    public void SupportedFromStateTypes_ProduceNoDiagnostics(string fromStateExpression)
    {
        var descriptor = """
            [ChainedProjector("LoanStateProjector")]
            [ChainStage(1, typeof(CopyStateProjector), nameof(LoanState.Copy))]
            [ChainStageTag(1, "copy")]
            [ChainStage(2, typeof(MemberStateProjector), nameof(LoanState.Member))]
            [ChainStageTag(2, "member", FromStage = 1, FromState = __FROMSTATE__)]
            public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
            """.Replace("__FROMSTATE__", fromStateExpression, StringComparison.Ordinal);
        var source = StageProjectors + "\n" + descriptor;

        Assert.Empty(GetChainDiagnostics(Run(source)));
    }

    [Theory]
    [InlineData("nameof(CopyState.Matrix)")]
    [InlineData("nameof(CopyState.Objects)")]
    [InlineData("nameof(CopyState.NonGenericEnumerable)")]
    [InlineData("nameof(CopyState.Map)")]
    [InlineData("nameof(CopyState.GenericScalar)")]
    [InlineData("nameof(CopyState.Callback)")]
    [InlineData("nameof(CopyState.ObjectValue)")]
    [InlineData("nameof(CopyState.Comparable)")]
    [InlineData("nameof(CopyState.Jagged)")]
    [InlineData("nameof(CopyState.NullableImmutable)")]
    [InlineData("nameof(CopyState.NullableImmutableElements)")]
    [InlineData("nameof(CopyState.NullableGenericElements)")]
    [InlineData("nameof(CopyState.ActionArray)")]
    [InlineData("nameof(CopyState.ComparableArray)")]
    [InlineData("nameof(CopyState.DynamicArray)")]
    public void UnsupportedFromStateTypes_ReportFil207(string fromStateExpression)
    {
        var descriptor = """
            [ChainedProjector("LoanStateProjector")]
            [ChainStage(1, typeof(CopyStateProjector), nameof(LoanState.Copy))]
            [ChainStageTag(1, "copy")]
            [ChainStage(2, typeof(MemberStateProjector), nameof(LoanState.Member))]
            [ChainStageTag(2, "member", FromStage = 1, FromState = __FROMSTATE__)]
            public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
            """.Replace("__FROMSTATE__", fromStateExpression, StringComparison.Ordinal);
        var source = StageProjectors + "\n" + descriptor;

        var diagnostic = Assert.Single(GetChainDiagnostics(Run(source)));

        Assert.Equal(DiagnosticDescriptors.InvalidChainStageTagId, diagnostic.Id);
        AssertLocationLine(source, diagnostic, "FromState = " + fromStateExpression);
    }

    [Theory]
    [InlineData("")]
    [InlineData("bad:")]
    public void InvalidTagParameterName_ReportsFil207(string tagParameter)
    {
        var descriptor = """
            [ChainedProjector("LoanStateProjector")]
            [ChainStage(1, typeof(CopyStateProjector), nameof(LoanState.Copy))]
            [ChainStageTag(1, "__TAG__")]
            [ChainStageTag(1, "copy")]
            public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
            """.Replace("__TAG__", tagParameter, StringComparison.Ordinal);
        var source = StageProjectors + "\n" + descriptor;

        var diagnostic = Assert.Single(GetChainDiagnostics(Run(source)));

        Assert.Equal(DiagnosticDescriptors.InvalidChainStageTagId, diagnostic.Id);
    }

    [Fact]
    public void DuplicateStageTagSource_ReportsFil207()
    {
        const string descriptor = """
            [ChainedProjector("LoanStateProjector")]
            [ChainStage(1, typeof(CopyStateProjector), nameof(LoanState.Copy))]
            [ChainStageTag(1, "copy")]
            [ChainStageTag(1, "copy")]
            public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
            """;
        var source = StageProjectors + "\n" + descriptor;

        var diagnostic = Assert.Single(GetChainDiagnostics(Run(source)));

        Assert.Equal(DiagnosticDescriptors.InvalidChainStageTagId, diagnostic.Id);
    }

    [Fact]
    public void InvalidCommandTagFromName_ReportsFil207()
    {
        const string descriptor = """
            [ChainedProjector("LoanStateProjector")]
            [ChainStage(1, typeof(CopyStateProjector), nameof(LoanState.Copy))]
            [ChainStageTag(1, "copy", From = "bad:")]
            public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
            """;
        var source = StageProjectors + "\n" + descriptor;

        var diagnostic = Assert.Single(GetChainDiagnostics(Run(source)));

        Assert.Equal(DiagnosticDescriptors.InvalidChainStageTagId, diagnostic.Id);
    }

    [Fact]
    public void DuplicateCompositeStateProperty_ReportsFil206()
    {
        const string descriptor = """
            [ChainedProjector("LoanStateProjector")]
            [ChainStage(1, typeof(CopyStateProjector), nameof(LoanState.Copy))]
            [ChainStageTag(1, "copy")]
            [ChainStage(2, typeof(CopyStateProjector), nameof(LoanState.Copy))]
            [ChainStageTag(2, "copy")]
            public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
            """;
        var source = StageProjectors + "\n" + descriptor;

        var diagnostics = GetChainDiagnostics(Run(source));

        Assert.Contains(diagnostics, static diagnostic => diagnostic.Id == DiagnosticDescriptors.InvalidChainedProjectorId);
    }

    [Fact]
    public void EmptyStatePropertyName_ReportsFil206()
    {
        const string descriptor = """
            [ChainedProjector("LoanStateProjector")]
            [ChainStage(1, typeof(CopyStateProjector), "")]
            [ChainStageTag(1, "copy")]
            public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
            """;
        var source = StageProjectors + "\n" + descriptor;

        var diagnostic = Assert.Single(GetChainDiagnostics(Run(source)));

        Assert.Equal(DiagnosticDescriptors.InvalidChainedProjectorId, diagnostic.Id);
    }

    [Theory]
    [InlineData("typeof(object)")]
    [InlineData("typeof(List<>)")]
    [InlineData("typeof(IDisposable)")]
    public void InvalidStageProjectorType_ReportsFil206(string projectorTypeExpression)
    {
        var descriptor = """
            [ChainedProjector("LoanStateProjector")]
            [ChainStage(1, __PROJECTOR__, nameof(LoanState.Copy))]
            [ChainStageTag(1, "copy")]
            public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
            """.Replace("__PROJECTOR__", projectorTypeExpression, StringComparison.Ordinal);
        var source = StageProjectors + "\n" + descriptor;

        var diagnostic = Assert.Single(GetChainDiagnostics(Run(source)));

        Assert.Equal(DiagnosticDescriptors.InvalidChainedProjectorId, diagnostic.Id);
    }

    [Fact]
    public void AbstractCompositeState_ReportsFil206()
    {
        const string descriptor = """
            [ChainedProjector("AbstractLoanProjector")]
            [ChainStage(1, typeof(CopyStateProjector), nameof(AbstractLoanState.Copy))]
            [ChainStageTag(1, "copy")]
            public sealed partial class AbstractLoanProjector : IChainedProjector<AbstractLoanState>;
            """;
        var source = StageProjectors + "\n" + descriptor;

        var diagnostic = Assert.Single(GetChainDiagnostics(Run(source)));

        Assert.Equal(DiagnosticDescriptors.InvalidChainedProjectorId, diagnostic.Id);
    }

    [Fact]
    public void TwoWildcardStages_ReportFil208()
    {
        const string wildcardMember = """
            [Projector("MemberStateProjector")]
            [QueryEventTypes]
            [QueryTagParameters("member")]
            public sealed partial class MemberStateProjector : IProjector<MemberState>
            {
                public static MemberState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
                public static MemberState Project(DcbEventSequenced domainEvent, MemberState state) => throw new NotImplementedException();
            }
            """;
        const string wildcardBook = """
            [Projector("BookStateProjector")]
            [QueryEventTypes]
            [QueryTagParameters("book")]
            public sealed partial class BookStateProjector : IProjector<BookState>
            {
                public static BookState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
                public static BookState Project(DcbEventSequenced domainEvent, BookState state) => throw new NotImplementedException();
            }
            """;
        var projectors = ReplaceProjector(StageProjectors, "MemberStateProjector", wildcardMember);
        projectors = ReplaceProjector(projectors, "BookStateProjector", wildcardBook);
        var source = projectors + "\n" + ValidDescriptor;

        var diagnostics = GetChainDiagnostics(Run(source));

        Assert.Contains(diagnostics, static diagnostic => diagnostic.Id == DiagnosticDescriptors.DuplicateChainStageEventTypeId);
    }

    [Fact]
    public void StageProjectorWithQueryTagsAndFromTagParameters_ProducesNoChainDiagnostics()
    {
        const string taggedProjector = """
            [Projector("MemberStateProjector")]
            [QueryEventTypes("MemberSuspended")]
            [QueryTags("tenant:1")]
            [QueryTagParameters("member", From = "member-id")]
            public sealed partial class MemberStateProjector : IProjector<MemberState>
            {
                public static MemberState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
                public static MemberState Project(DcbEventSequenced domainEvent, MemberState state) => throw new NotImplementedException();
            }
            """;
        var projectors = ReplaceProjector(StageProjectors, "MemberStateProjector", taggedProjector);
        var descriptor = """
            [ChainedProjector("LoanStateProjector")]
            [ChainStage(1, typeof(CopyStateProjector), nameof(LoanState.Copy))]
            [ChainStageTag(1, "copy")]
            [ChainStage(2, typeof(MemberStateProjector), nameof(LoanState.Member))]
            [ChainStageTag(2, "member", FromStage = 1, FromState = nameof(CopyState.BorrowerId))]
            public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
            """;
        var source = projectors + "\n" + descriptor;

        Assert.Empty(GetChainDiagnostics(Run(source)));
    }

    [Fact]
    public void NullableValueCompositeStateProperty_MatchesUnderlyingStageState()
    {
        const string extraState = """

            public struct CopyValueState
            {
                public bool Flag { get; init; }
            }

            [Projector("CopyValueStateProjector")]
            [QueryEventTypes("CopyValueEvent")]
            [QueryTagParameters("copy")]
            public sealed partial class CopyValueStateProjector : IProjector<CopyValueState>
            {
                public static CopyValueState Project(DcbEventSequenced domainEvent) => new() { Flag = true };
                public static CopyValueState Project(DcbEventSequenced domainEvent, CopyValueState state) => state;
            }

            public sealed record NullableValueLoanState
            {
                public CopyValueState? Value { get; init; }
            }
            """;
        const string descriptor = """
            [ChainedProjector("NullableValueLoanProjector")]
            [ChainStage(1, typeof(CopyValueStateProjector), nameof(NullableValueLoanState.Value))]
            [ChainStageTag(1, "copy")]
            public sealed partial class NullableValueLoanProjector : IChainedProjector<NullableValueLoanState>;
            """;
        var source = StageProjectors + extraState + "\n" + descriptor;

        Assert.Empty(GetChainDiagnostics(Run(source)));
    }

    [Theory]
    [InlineData("invalid-chained", "FILIN206", "Invalid chained projector declaration", "Chained projector '{0}' has an invalid declaration", "A [ChainedProjector] descriptor")]
    [InlineData("invalid-tag", "FILIN207", "Invalid chain stage tag source", "Chained projector '{0}' has an invalid tag source", "Each [ChainStageTag]")]
    [InlineData("duplicate", "FILIN208", "Chain stages share an event type", "Event type '{0}' is declared by multiple stages", "A chained projector dispatches")]
    public void ChainDiagnostics_HaveMetadataLocalizationAndEnglishFallback(
        string key,
        string expectedId,
        string expectedEnglishTitle,
        string expectedEnglishMessageStart,
        string expectedEnglishDescriptionStart)
    {
        var descriptor = key switch
        {
            "invalid-chained" => DiagnosticDescriptors.InvalidChainedProjector,
            "invalid-tag" => DiagnosticDescriptors.InvalidChainStageTag,
            _ => DiagnosticDescriptors.DuplicateChainStageEventType,
        };

        Assert.Equal(expectedId, descriptor.Id);
        Assert.Equal("Design", descriptor.Category);
        Assert.Equal(DiagnosticSeverity.Warning, descriptor.DefaultSeverity);
        Assert.Equal(
            "https://github.com/ppetukhov/filin/blob/main/docs/en/analyzer-rules.md#" + expectedId.ToLowerInvariant(),
            descriptor.HelpLinkUri);

        var english = CultureInfo.InvariantCulture;
        var russian = CultureInfo.GetCultureInfo("ru");
        var fallback = CultureInfo.GetCultureInfo("de");

        Assert.Equal(expectedEnglishTitle, descriptor.Title.ToString(english));
        Assert.StartsWith(expectedEnglishMessageStart, descriptor.MessageFormat.ToString(english), StringComparison.Ordinal);
        Assert.StartsWith(expectedEnglishDescriptionStart, descriptor.Description.ToString(english), StringComparison.Ordinal);
        Assert.Equal(expectedEnglishTitle, descriptor.Title.ToString(fallback));
        Assert.StartsWith(expectedEnglishMessageStart, descriptor.MessageFormat.ToString(fallback), StringComparison.Ordinal);

        Assert.NotEqual(expectedEnglishTitle, descriptor.Title.ToString(russian));
        Assert.DoesNotContain("{", descriptor.Title.ToString(russian), StringComparison.Ordinal);
        Assert.EndsWith(".", descriptor.MessageFormat.ToString(russian), StringComparison.Ordinal);
    }

    [Fact]
    public void NullStageProjectorArgument_ReportsFil206()
    {
        const string descriptor = """
            [ChainedProjector("LoanStateProjector")]
            [ChainStage(1, null, nameof(LoanState.Copy))]
            [ChainStageTag(1, "copy")]
            public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
            """;
        var source = StageProjectors + "\n" + descriptor;

        var diagnostics = GetChainDiagnostics(Run(source));

        var diagnostic = Assert.Single(diagnostics, static item => item.Id == DiagnosticDescriptors.InvalidChainedProjectorId);
        Assert.Contains("Sample.LoanStateProjector", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public void NullStatePropertyArgument_ReportsFil206()
    {
        const string descriptor = """
            [ChainedProjector("LoanStateProjector")]
            [ChainStage(1, typeof(CopyStateProjector), null)]
            [ChainStageTag(1, "copy")]
            public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
            """;
        var source = StageProjectors + "\n" + descriptor;

        var diagnostics = GetChainDiagnostics(Run(source));

        Assert.Contains(diagnostics, static diagnostic => diagnostic.Id == DiagnosticDescriptors.InvalidChainedProjectorId);
    }

    [Fact]
    public void ZeroStageNumber_ReportsFil206AndFil207()
    {
        const string descriptor = """
            [ChainedProjector("LoanStateProjector")]
            [ChainStage(0, typeof(CopyStateProjector), nameof(LoanState.Copy))]
            [ChainStageTag(1, "copy")]
            public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
            """;
        var source = StageProjectors + "\n" + descriptor;

        var diagnostics = GetChainDiagnostics(Run(source));

        Assert.Contains(diagnostics, static diagnostic => diagnostic.Id == DiagnosticDescriptors.InvalidChainedProjectorId);
        Assert.Contains(diagnostics, static diagnostic => diagnostic.Id == DiagnosticDescriptors.InvalidChainStageTagId);
    }

    [Fact]
    public void NullTagParameterArgument_ReportsFil207()
    {
        const string descriptor = """
            [ChainedProjector("LoanStateProjector")]
            [ChainStage(1, typeof(CopyStateProjector), nameof(LoanState.Copy))]
            [ChainStageTag(1, null)]
            public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
            """;
        var source = StageProjectors + "\n" + descriptor;

        var diagnostics = GetChainDiagnostics(Run(source));

        Assert.Contains(diagnostics, static diagnostic => diagnostic.Id == DiagnosticDescriptors.InvalidChainStageTagId);
    }

    [Fact]
    public void DerivedTagFromStageWithInvalidProjector_ReportsFil207()
    {
        const string descriptor = """
            [ChainedProjector("LoanStateProjector")]
            [ChainStage(1, typeof(NotAProjector), nameof(LoanState.Copy))]
            [ChainStageTag(1, "copy")]
            [ChainStage(2, typeof(MemberStateProjector), nameof(LoanState.Member))]
            [ChainStageTag(2, "member", FromStage = 1, FromState = nameof(CopyState.BorrowerId))]
            public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
            """;
        var source = StageProjectors + "\n" + descriptor;

        var diagnostics = GetChainDiagnostics(Run(source));

        Assert.Contains(diagnostics, static diagnostic => diagnostic.Id == DiagnosticDescriptors.InvalidChainedProjectorId);
        var tagDiagnostic = Assert.Single(diagnostics, static diagnostic => diagnostic.Id == DiagnosticDescriptors.InvalidChainStageTagId);
        AssertLocationLine(source, tagDiagnostic, "FromState = nameof(CopyState.BorrowerId)");
    }

    [Fact]
    public void StageWithQueryIdOnlyTagParameter_ProducesNoChainDiagnostics()
    {
        const string memberProjector = """
            [Projector("MemberStateProjector")]
            [QueryEventTypes(0, "MemberSuspended")]
            [QueryTagParameters(1, "member")]
            public sealed partial class MemberStateProjector : IProjector<MemberState>
            {
                public static MemberState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
                public static MemberState Project(DcbEventSequenced domainEvent, MemberState state) => throw new NotImplementedException();
            }
            """;
        var projectors = ReplaceProjector(StageProjectors, "MemberStateProjector", memberProjector);
        const string descriptor = """
            [ChainedProjector("LoanStateProjector")]
            [ChainStage(1, typeof(MemberStateProjector), nameof(LoanState.Member))]
            [ChainStageTag(1, "member")]
            public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
            """;
        var source = projectors + "\n" + descriptor;

        Assert.Empty(GetChainDiagnostics(Run(source)));
    }

    [Fact]
    public void StageWithoutQueryTagParameters_ProducesNoChainDiagnostics()
    {
        const string memberProjector = """
            [Projector("MemberStateProjector")]
            [QueryEventTypes("MemberSuspended")]
            [QueryTags("tenant:1")]
            public sealed partial class MemberStateProjector : IProjector<MemberState>
            {
                public static MemberState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
                public static MemberState Project(DcbEventSequenced domainEvent, MemberState state) => throw new NotImplementedException();
            }
            """;
        var projectors = ReplaceProjector(StageProjectors, "MemberStateProjector", memberProjector);
        const string descriptor = """
            [ChainedProjector("LoanStateProjector")]
            [ChainStage(1, typeof(MemberStateProjector), nameof(LoanState.Member))]
            public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
            """;
        var source = projectors + "\n" + descriptor;

        Assert.Empty(GetChainDiagnostics(Run(source)));
    }

    static GeneratorRunResult Run(string source) => GeneratorHarness.Run(source);

    static ImmutableArray<Diagnostic> GetChainDiagnostics(GeneratorRunResult result) =>
        [.. result.Diagnostics.Where(static diagnostic => diagnostic.Id is "FILIN206" or "FILIN207" or "FILIN208")];

    static string ReplaceProjector(string source, string projectorName, string replacement)
    {
        var start = source.IndexOf("[Projector(\"" + projectorName + "\")]", StringComparison.Ordinal);
        Assert.True(start >= 0, "Projector not found: " + projectorName);
        var classStart = source.IndexOf('{', start);
        Assert.True(classStart >= 0, "Projector body not found: " + projectorName);
        var depth = 0;
        var end = classStart;

        for (; end < source.Length; end++)
        {
            if (source[end] == '{')
            {
                depth++;
            }
            else if (source[end] == '}')
            {
                depth--;

                if (depth == 0)
                {
                    break;
                }
            }
        }

        Assert.True(end < source.Length, "Projector end not found: " + projectorName);
        return source[..start] + replacement + source[(end + 1)..];
    }

    static int LineOf(string source, string marker)
    {
        var index = source.IndexOf(marker, StringComparison.Ordinal);
        Assert.True(index >= 0, "Marker not found: " + marker);
        var line = 0;

        for (var i = 0; i < index; i++)
        {
            if (source[i] == '\n')
            {
                line++;
            }
        }

        return line;
    }

    static void AssertLocationLine(string source, Diagnostic diagnostic, string marker)
    {
        Assert.Equal(LineOf(source, marker), diagnostic.Location.GetLineSpan().StartLinePosition.Line);
    }
}
