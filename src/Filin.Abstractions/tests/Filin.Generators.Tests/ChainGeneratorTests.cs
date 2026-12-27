using System.Reflection;
using System.Runtime.Loader;

using Filin.Configuration;

using Microsoft.CodeAnalysis;

namespace Filin.Generators.Tests;

public sealed class ChainGeneratorTests
{
    const string RepresentativeChainSource = """
        using System;
        using System.Collections.Generic;
        using Filin;

        namespace Sample;

        public sealed record CopyLoanState
        {
            public string? BorrowerId { get; init; }
            public string? BookId { get; init; }
        }

        public sealed record MemberStatusState
        {
            public bool IsSuspended { get; init; }
        }

        public sealed record ReserveBookState
        {
            public bool HasReservations { get; init; }
        }

        public sealed record LoanState
        {
            public CopyLoanState? Copy { get; init; }
            public MemberStatusState? Member { get; init; }
            public ReserveBookState? Book { get; init; }
        }

        [Projector("CopyLoanStateProjector")]
        [QueryEventTypes("CopyLent")]
        [QueryTagParameters("copy")]
        public sealed partial class CopyLoanStateProjector : IProjector<CopyLoanState>
        {
            public static CopyLoanState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
            public static CopyLoanState Project(DcbEventSequenced domainEvent, CopyLoanState state) => throw new NotImplementedException();
        }

        [Projector("MemberStatusStateProjector")]
        [QueryEventTypes("MemberSuspended")]
        [QueryTagParameters("member")]
        public sealed partial class MemberStatusStateProjector : IProjector<MemberStatusState>
        {
            public static MemberStatusState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
            public static MemberStatusState Project(DcbEventSequenced domainEvent, MemberStatusState state) => throw new NotImplementedException();
        }

        [Projector("ReserveBookStateProjector")]
        [QueryEventTypes("BookReserved")]
        [QueryTagParameters("book")]
        public sealed partial class ReserveBookStateProjector : IProjector<ReserveBookState>
        {
            public static ReserveBookState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
            public static ReserveBookState Project(DcbEventSequenced domainEvent, ReserveBookState state) => throw new NotImplementedException();
        }

        [ChainedProjector("LoanStateProjector")]
        [ChainStage(1, typeof(CopyLoanStateProjector), nameof(LoanState.Copy))]
        [ChainStageTag(1, "copy")]
        [ChainStage(2, typeof(MemberStatusStateProjector), nameof(LoanState.Member))]
        [ChainStageTag(2, "member", FromStage = 1, FromState = nameof(CopyLoanState.BorrowerId))]
        [ChainStage(3, typeof(ReserveBookStateProjector), nameof(LoanState.Book))]
        [ChainStageTag(3, "book", FromStage = 1, FromState = nameof(CopyLoanState.BookId))]
        public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
        """;

    const string FanOutChainSource = """
        using System;
        using System.Collections.Generic;
        using Filin;

        namespace Sample;

        public sealed record CopyLoanState
        {
            public string? BorrowerId { get; init; }
            public List<string>? BookIds { get; init; }
        }

        public sealed record MemberStatusState
        {
            public bool IsSuspended { get; init; }
        }

        public sealed record ReserveBookState
        {
            public bool HasReservations { get; init; }
        }

        public sealed record LoanState
        {
            public CopyLoanState? Copy { get; init; }
            public MemberStatusState? Member { get; init; }
            public ReserveBookState? Book { get; init; }
        }

        [Projector("CopyLoanStateProjector")]
        [QueryEventTypes("CopyLent")]
        [QueryTagParameters("copy")]
        public sealed partial class CopyLoanStateProjector : IProjector<CopyLoanState>
        {
            public static CopyLoanState Project(DcbEventSequenced domainEvent) => new() { BorrowerId = "from-event" };
            public static CopyLoanState Project(DcbEventSequenced domainEvent, CopyLoanState state) => state with { BorrowerId = "updated" };
        }

        [Projector("MemberStatusStateProjector")]
        [QueryEventTypes("MemberSuspended")]
        [QueryTagParameters("member")]
        public sealed partial class MemberStatusStateProjector : IProjector<MemberStatusState>
        {
            public static MemberStatusState Project(DcbEventSequenced domainEvent) => new() { IsSuspended = true };
            public static MemberStatusState Project(DcbEventSequenced domainEvent, MemberStatusState state) => state with { IsSuspended = true };
        }

        [Projector("ReserveBookStateProjector")]
        [QueryEventTypes("BookReserved")]
        [QueryTagParameters("book")]
        public sealed partial class ReserveBookStateProjector : IProjector<ReserveBookState>
        {
            public static ReserveBookState Project(DcbEventSequenced domainEvent) => new() { HasReservations = true };
            public static ReserveBookState Project(DcbEventSequenced domainEvent, ReserveBookState state) => state with { HasReservations = true };
        }

        [ChainedProjector("LoanStateProjector")]
        [ChainStage(1, typeof(CopyLoanStateProjector), nameof(LoanState.Copy))]
        [ChainStageTag(1, "copy")]
        [ChainStage(2, typeof(MemberStatusStateProjector), nameof(LoanState.Member))]
        [ChainStageTag(2, "member", FromStage = 1, FromState = nameof(CopyLoanState.BorrowerId))]
        [ChainStage(3, typeof(ReserveBookStateProjector), nameof(LoanState.Book))]
        [ChainStageTag(3, "book", FromStage = 1, FromState = nameof(CopyLoanState.BookIds))]
        public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;

        public static class ChainTestApi
        {
            public static DcbQuery Root(string tag) => LoanStateProjector.GetQuery(new Tags(new Tag[] { new Tag(tag) }));

            public static DcbQuery Stage(int stage, string tag, bool includeCopy, string? borrowerId, string[] bookIds)
            {
                LoanState? state = includeCopy
                    ? new LoanState { Copy = new CopyLoanState { BorrowerId = borrowerId, BookIds = new List<string>(bookIds) } }
                    : null;
                return LoanStateProjector.GetStageQuery(stage, new Tags(new Tag[] { new Tag(tag) }), state);
            }

            public static string ProjectorId() => LoanStateProjector.ProjectorId.Value;

            public static bool InMemoryOnly() => LoanStateProjector.InMemoryOnly;

            public static ProjectionId ProjectionId(string tag) => LoanStateProjector.GetProjectionId(new Tags(new Tag[] { new Tag(tag) }));

            public static string ProjectCopy() =>
                LoanStateProjector.Project(new DcbEventSequenced(new EventPosition(1), DateTimeOffset.UnixEpoch, new DcbEvent { EventType = new EventType("CopyLent"), Payload = new object() })).Copy?.BorrowerId ?? string.Empty;

            public static string ProjectCopyAgain()
            {
                var state = new LoanState { Copy = new CopyLoanState { BorrowerId = "existing" } };
                return LoanStateProjector.Project(new DcbEventSequenced(new EventPosition(2), DateTimeOffset.UnixEpoch, new DcbEvent { EventType = new EventType("CopyLent"), Payload = new object() }), state).Copy?.BorrowerId ?? string.Empty;
            }

            public static string ProjectMember() =>
                LoanStateProjector.Project(new DcbEventSequenced(new EventPosition(3), DateTimeOffset.UnixEpoch, new DcbEvent { EventType = new EventType("MemberSuspended"), Payload = new object() })).Member?.IsSuspended.ToString() ?? string.Empty;

            public static void ThrowUnknown() =>
                LoanStateProjector.Project(new DcbEventSequenced(new EventPosition(4), DateTimeOffset.UnixEpoch, new DcbEvent { EventType = new EventType("UnknownEvent"), Payload = new object() }));
        }
        """;

    [Fact]
    public void Chain_RepresentativeStages_GeneratesDescriptorAndQueries()
    {
        var result = GeneratorTestHelper.RunAndAssertCompiles(RepresentativeChainSource);

        GeneratorTestHelper.VerifySources(result);
    }

    [Fact]
    public void Chain_FanOutAndNullableFromState_GeneratesQueryBuilders()
    {
        var result = GeneratorTestHelper.RunAndAssertCompiles(FanOutChainSource);

        GeneratorTestHelper.VerifySources(result);
    }

    [Fact]
    public void Chain_RuntimeQueries_ProduceExpectedItems()
    {
        var assembly = CompileAndLoad(FanOutChainSource, "ChainRuntimeQueries_" + Guid.NewGuid().ToString("N"));
        var api = assembly.GetType("Sample.ChainTestApi", throwOnError: true)!;

        var rootQuery = (DcbQuery)api.GetMethod("Root")!.Invoke(null, ["copy:c1"])!;
        Assert.Equal(ExpectedQuery(("CopyLent", "copy:c1")), rootQuery);

        var stage1 = (DcbQuery)InvokeStage(api, 1, "copy:c1", includeCopy: false, borrowerId: null, bookIds: []);
        Assert.Equal(ExpectedQuery(("CopyLent", "copy:c1")), stage1);

        var stage2 = (DcbQuery)InvokeStage(api, 2, "copy:c1", includeCopy: true, borrowerId: "m1", bookIds: []);
        Assert.Equal(ExpectedQuery(("MemberSuspended", "member:m1")), stage2);

        var stage2Null = (DcbQuery)InvokeStage(api, 2, "copy:c1", includeCopy: true, borrowerId: null, bookIds: []);
        Assert.True(stage2Null.IsEmpty);

        var stage2MissingState = (DcbQuery)InvokeStage(api, 2, "copy:c1", includeCopy: false, borrowerId: "m1", bookIds: []);
        Assert.True(stage2MissingState.IsEmpty);

        var stage3 = (DcbQuery)InvokeStage(api, 3, "copy:c1", includeCopy: true, borrowerId: "m1", bookIds: ["b1", "b2"]);
        Assert.Equal(ExpectedQuery(("BookReserved", "book:b1"), ("BookReserved", "book:b2")), stage3);

        var stage3Empty = (DcbQuery)InvokeStage(api, 3, "copy:c1", includeCopy: true, borrowerId: "m1", bookIds: []);
        Assert.True(stage3Empty.IsEmpty);

        Assert.Equal("LoanStateProjector", (string)api.GetMethod("ProjectorId")!.Invoke(null, null)!);
        Assert.True((bool)api.GetMethod("InMemoryOnly")!.Invoke(null, null)!);
        Assert.Equal(new ProjectionId(new ProjectorId("LoanStateProjector"), new IdSpan("copy:c1")), (ProjectionId)api.GetMethod("ProjectionId")!.Invoke(null, ["copy:c1"])!);

        var missingTag = Assert.Throws<TargetInvocationException>(() => api.GetMethod("Root")!.Invoke(null, ["other:c1"]));
        var argumentException = Assert.IsType<ArgumentException>(missingTag.InnerException);
        Assert.Contains("Required tag started with copy:", argumentException.Message, StringComparison.Ordinal);
        Assert.Equal("copy:", argumentException.Data["TagParameter"]);

        Assert.Equal("from-event", (string)api.GetMethod("ProjectCopy")!.Invoke(null, null)!);
        Assert.Equal("updated", (string)api.GetMethod("ProjectCopyAgain")!.Invoke(null, null)!);
        Assert.Equal("True", (string)api.GetMethod("ProjectMember")!.Invoke(null, null)!);

        var unknown = Assert.Throws<TargetInvocationException>(() => api.GetMethod("ThrowUnknown")!.Invoke(null, null));
        Assert.IsType<MediatorException>(unknown.InnerException);

        var descriptorType = assembly.GetType("Sample.LoanStateProjector", throwOnError: true)!;
        Assert.Equal(3, descriptorType.GetField("ChainStageCount")!.GetRawConstantValue());
        var outOfRange = Assert.Throws<TargetInvocationException>(() =>
            descriptorType.GetMethod("GetStageQuery")!.Invoke(null, [99, new Tags(), null]));
        Assert.IsType<ArgumentOutOfRangeException>(outOfRange.InnerException);
    }

    [Fact]
    public void Chain_NonRecordCompositeState_GeneratesCompileSafeInitComposition()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            public sealed record CopyState
            {
                public string? BorrowerId { get; init; }
            }

            public sealed class LoanState
            {
                public CopyState? Copy { get; init; }
                public string Marker { get; init; } = string.Empty;
            }

            [Projector("CopyStateProjector")]
            [QueryEventTypes("CopyLent")]
            [QueryTagParameters("copy")]
            public sealed partial class CopyStateProjector : IProjector<CopyState>
            {
                public static CopyState Project(DcbEventSequenced domainEvent) => new() { BorrowerId = "new" };
                public static CopyState Project(DcbEventSequenced domainEvent, CopyState state) => state with { BorrowerId = "updated" };
            }

            [ChainedProjector("LoanStateProjector")]
            [ChainStage(1, typeof(CopyStateProjector), nameof(LoanState.Copy))]
            [ChainStageTag(1, "copy")]
            public sealed partial class LoanStateProjector : IChainedProjector<LoanState>;
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        Assert.Empty(result.CompilationErrors);
    }

    [Fact]
    public void Chain_ManifestRegistersCompositeStateProjector()
    {
        var assembly = CompileAndLoad(RepresentativeChainSource, "ChainManifest_" + Guid.NewGuid().ToString("N"));
        var providerType = assembly.GetTypes().Single(static type => typeof(TypeManifestProviderBase).IsAssignableFrom(type) && !type.IsAbstract);
        var provider = (TypeManifestProviderBase)Activator.CreateInstance(providerType, nonPublic: true)!;
        var options = new TypeManifestOptions();

        provider.Configure(options);

        var projectorEntry = Assert.Single(options.ProjectorTypes, static pair => pair.Key.Name == "LoanState");
        Assert.Equal("LoanState", projectorEntry.Key.Name);
        Assert.Equal("LoanStateProjector", projectorEntry.Value.Name);
        var projectionEntry = Assert.Single(options.ProjectionTypes, static pair => pair.Key.Value == "LoanStateProjector");
        Assert.Equal("LoanStateProjector", projectionEntry.Key.Value);
        Assert.Equal("LoanState", projectionEntry.Value.Name);
    }

    static object InvokeStage(Type api, int stage, string tag, bool includeCopy, string? borrowerId, string[] bookIds) =>
        api.GetMethod("Stage")!.Invoke(null, [stage, tag, includeCopy, borrowerId, bookIds])!;

    static DcbQuery ExpectedQuery(params (string EventType, string Tag)[] items)
    {
        var queryItems = items
            .Select(static item => new DcbQueryItem(new EventTypes(new EventType[] { item.EventType }), new Tags(new Tag[] { item.Tag })))
            .ToArray();
        return new DcbQuery(queryItems);
    }

    static Assembly CompileAndLoad(string source, string assemblyName)
    {
        var result = GeneratorTestHelper.RunAndAssertCompiles(source, assemblyName: assemblyName);
        Assert.Empty(result.CompilationErrors);

        using var stream = new MemoryStream();
        var emitResult = result.OutputCompilation.Emit(stream);
        Assert.True(emitResult.Success, string.Join(Environment.NewLine, emitResult.Diagnostics));

        return AssemblyLoadContext.Default.LoadFromStream(new MemoryStream(stream.ToArray()));
    }
}
