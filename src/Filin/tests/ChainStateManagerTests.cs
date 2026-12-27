using System.Threading.Tasks.Dataflow;

using Filin.Internal;
using Filin.Storage;

using Microsoft.Extensions.Logging.Abstractions;

namespace Filin.Tests;

public partial class ChainStateManagerTests
{
    [Fact]
    public async Task LoadState_TwoStageCopyToMember_ReadsRootThenDerivedAndComposesCompositeState()
    {
        var store = new RecordingEventStore(
        [
            CreateEvent(1, "CopyLent", tag: "copy:c1", payload: "m1"),
            CreateEvent(3, "MemberSuspended", tag: "member:m1", payload: "suspended")
        ]);
        var projector = CreateCopyMemberBookProjector();
        using var harness = new ChainHarness<ChainCompositeState>(store, projector);

        var (request, response) = await harness.LoadAsync(TagsOf("copy:c1"), checkChainConflicts: true, TestContext.Current.CancellationToken);

        Assert.Null(request.Exception);
        Assert.False(response.IsChainConflict);
        Assert.NotNull(response.State);
        Assert.Equal("copy:c1", response.State.Copy?.CopyId);
        Assert.Equal("m1", response.State.Copy?.BorrowerId);
        Assert.Equal("member:m1", response.State.Member?.MemberTag);
        Assert.Null(response.State.Book);
        Assert.Equal(new EventPosition(3), response.HighWatermark);
        Assert.Equal(new EventPosition(3), response.Metadata.Position);
        Assert.Equal(StateStatus.Created, response.Metadata.Status);

        Assert.Equal(2, store.ReadCalls.Count);
        Assert.Equal(ExpectedQuery(("CopyLent", "copy:c1")), store.ReadCalls[0].Query);
        Assert.Equal(default, store.ReadCalls[0].After);
        Assert.Equal(ExpectedQuery(("MemberSuspended", "member:m1")), store.ReadCalls[1].Query);
        Assert.Equal(default, store.ReadCalls[1].After);
        Assert.Equal(ExpectedQuery(("CopyLent", "copy:c1"), ("MemberSuspended", "member:m1")), response.AccumulatedQuery);
    }

    [Fact]
    public async Task LoadState_TwoStageCopyToMemberAndBook_ComposesAllStages()
    {
        var store = new RecordingEventStore(
        [
            CreateEvent(1, "CopyLent", tag: "copy:c1", payload: "m1|b1"),
            CreateEvent(2, "MemberSuspended", tag: "member:m1", payload: "suspended"),
            CreateEvent(4, "BookReserved", tag: "book:b1", payload: "reserved")
        ]);
        var projector = CreateCopyMemberBookProjector();
        using var harness = new ChainHarness<ChainCompositeState>(store, projector);

        var (_, response) = await harness.LoadAsync(TagsOf("copy:c1"), checkChainConflicts: true, TestContext.Current.CancellationToken);

        Assert.NotNull(response.State);
        Assert.Equal("m1", response.State.Copy?.BorrowerId);
        Assert.Equal("member:m1", response.State.Member?.MemberTag);
        Assert.Equal("reserved", response.State.Book?.BookTag);
        Assert.Equal(3, store.ReadCalls.Count);
        Assert.Equal(ExpectedQuery(("CopyLent", "copy:c1"), ("MemberSuspended", "member:m1"), ("BookReserved", "book:b1")), response.AccumulatedQuery);
        Assert.Equal(new EventPosition(4), response.HighWatermark);
    }

    [Fact]
    public async Task LoadState_MultiLevelChain_StopsAtFixedPointAndOrdersStageEvents()
    {
        var store = new RecordingEventStore(
        [
            CreateEvent(1, "Level1", tag: "root:r1", payload: "l2"),
            CreateEvent(5, "Level2", tag: "level2:l2", payload: "l3"),
            CreateEvent(3, "Level3", tag: "level3:l3", payload: "done")
        ]);
        var projector = CreateMultiLevelProjector();
        using var harness = new ChainHarness<MultiLevelCompositeState>(store, projector);

        var (request, response) = await harness.LoadAsync(TagsOf("root:r1"), checkChainConflicts: true, TestContext.Current.CancellationToken);

        Assert.Null(request.Exception);
        Assert.NotNull(response.State);
        Assert.Equal("l2", response.State.Level1?.Next);
        Assert.Equal("l3", response.State.Level2?.Next);
        Assert.Equal("done", response.State.Level3?.Value);
        Assert.Equal(3, store.ReadCalls.Count);
        Assert.Equal(ExpectedQuery(("Level1", "root:r1"), ("Level2", "level2:l2"), ("Level3", "level3:l3")), response.AccumulatedQuery);
    }

    [Fact]
    public async Task LoadState_FanOut_EmitsOneItemPerCollectionValueAndFoldsOneStageState()
    {
        var store = new RecordingEventStore(
        [
            CreateEvent(1, "CopyLent", tag: "copy:c1", payload: "|b1,b2"),
            CreateEvent(2, "BookReserved", tag: "book:b1", payload: "first"),
            CreateEvent(4, "BookReserved", tag: "book:b2", payload: "second")
        ])
        {
            ReverseResults = true
        };
        var projector = CreateCopyMemberBookProjector();
        using var harness = new ChainHarness<ChainCompositeState>(store, projector);

        var (_, response) = await harness.LoadAsync(TagsOf("copy:c1"), checkChainConflicts: true, TestContext.Current.CancellationToken);

        Assert.NotNull(response.State);
        Assert.Equal(["book:b1", "book:b2"], response.State.Book?.Tags);
        Assert.Equal(2, response.State.Book?.Count);
        Assert.Equal(2, store.ReadCalls[1].Query.Count);
        Assert.Equal(ExpectedQuery(("BookReserved", "book:b1"), ("BookReserved", "book:b2")), store.ReadCalls[1].Query);
        Assert.Equal(ExpectedQuery(("CopyLent", "copy:c1"), ("BookReserved", "book:b1"), ("BookReserved", "book:b2")), response.AccumulatedQuery);
    }

    [Fact]
    public async Task LoadState_NullableDerivedTag_IsSkippedWhenNull()
    {
        var store = new RecordingEventStore(
        [
            CreateEvent(1, "CopyLent", tag: "copy:c1", payload: "|b1"),
            CreateEvent(2, "BookReserved", tag: "book:b1", payload: "reserved")
        ]);
        var projector = CreateCopyMemberBookProjector();
        using var harness = new ChainHarness<ChainCompositeState>(store, projector);

        var (_, response) = await harness.LoadAsync(TagsOf("copy:c1"), checkChainConflicts: true, TestContext.Current.CancellationToken);

        Assert.NotNull(response.State);
        Assert.NotNull(response.State.Copy);
        Assert.Null(response.State.Member);
        Assert.NotNull(response.State.Book);
        Assert.Equal(2, store.ReadCalls.Count);
        Assert.Equal(ExpectedQuery(("CopyLent", "copy:c1"), ("BookReserved", "book:b1")), response.AccumulatedQuery);
    }

    [Fact]
    public async Task LoadState_WhenNoEvents_ReturnsNullCompositeState()
    {
        var store = new RecordingEventStore();
        var projector = CreateCopyMemberBookProjector();
        using var harness = new ChainHarness<ChainCompositeState>(store, projector);

        var (_, response) = await harness.LoadAsync(TagsOf("copy:c1"), checkChainConflicts: true, TestContext.Current.CancellationToken);

        Assert.Null(response.State);
        Assert.Equal(StateStatus.Unchanged, response.Metadata.Status);
        Assert.Equal(default, response.Metadata.Position);
        Assert.Equal((EventPosition?)new EventPosition(0), response.HighWatermark);
        Assert.Equal(ExpectedQuery(("CopyLent", "copy:c1")), response.AccumulatedQuery);
        Assert.Single(store.ReadCalls);
    }

    [Fact]
    public async Task LoadState_DerivedTagChanges_RereadsStageFromStartAndDeduplicatesPositions()
    {
        var store = new RecordingEventStore(
        [
            CreateEvent(1, "CopyLent", tag: "copy:c1", payload: "t1"),
            CreateEvent(2, "CopyLent", tag: "copy:c2", payload: "t2"),
            CreateEvent(3, "MemberChanged", tag: "derived:t1", payload: "c2"),
            CreateEvent(4, "MemberChanged", tag: "derived:t2", payload: "done")
        ]);
        var projector = CreateDerivedTagChangeProjector();
        using var harness = new ChainHarness<DerivedTagCompositeState>(store, projector);

        var (request, response) = await harness.LoadAsync(TagsOf("copy:c1"), checkChainConflicts: true, TestContext.Current.CancellationToken);

        Assert.Null(request.Exception);
        Assert.False(response.IsChainConflict);
        Assert.NotNull(response.State);
        Assert.Equal(2, response.State.Copy?.Count);
        Assert.Equal("t2", response.State.Copy?.TagValue);
        Assert.Equal("done", response.State.Member?.NextTag);
        Assert.Equal(2, response.State.Member?.Count);
        Assert.Equal(4, store.ReadCalls.Count);
        Assert.All(store.ReadCalls, static call => Assert.Equal(default, call.After));
        Assert.Equal(ExpectedQuery(("CopyLent", "copy:c1")), store.ReadCalls[0].Query);
        Assert.Equal(ExpectedQuery(("MemberChanged", "derived:t1")), store.ReadCalls[1].Query);
        Assert.Equal(ExpectedQuery(("CopyLent", "copy:c1"), ("CopyLent", "copy:c2")), store.ReadCalls[2].Query);
        Assert.Equal(ExpectedQuery(("MemberChanged", "derived:t1"), ("MemberChanged", "derived:t2")), store.ReadCalls[3].Query);
        Assert.Equal(
            ExpectedQuery(
                ("CopyLent", "copy:c1"),
                ("CopyLent", "copy:c2"),
                ("MemberChanged", "derived:t1"),
                ("MemberChanged", "derived:t2")),
            response.AccumulatedQuery);
    }

    [Fact]
    public async Task LoadState_StageLimitExceeded_ThrowsMediatorException()
    {
        var store = new RecordingEventStore();
        var counter = 0;
        var projector = new DelegateChainProjector<LimitState>(
            stageCount: 1,
            getStageQuery: (_, _, _) =>
            {
                counter++;
                return ExpectedQuery(("Never", $"limit:{counter}"));
            },
            projectInitial: (_, _) => new LimitState(1),
            projectNext: (_, state, _) => state,
            composeState: static states => states[0] is LimitState state ? state : null);

        using var harness = new ChainHarness<LimitState>(store, projector);

        var (request, _) = await harness.LoadAsync(TagsOf("root:r1"), checkChainConflicts: true, TestContext.Current.CancellationToken);

        var exception = Assert.IsType<MediatorException>(request.Exception);
        Assert.Contains("32", exception.Message, StringComparison.Ordinal);
        Assert.Equal(ChainStateLoader<LimitState>.MaxChainStages, store.ReadCalls.Count);
    }

    [Fact]
    public async Task LoadState_EarlyConflict_AbortsWithoutStateAndExposesConflictSignal()
    {
        var store = new RecordingEventStore(
        [
            CreateEvent(1, "CopyLent", tag: "copy:c1", payload: "m1")
        ]);
        store.OnRead = (readIndex, _) =>
        {
            if (readIndex == 2)
            {
                store.AddEvent(CreateEvent(2, "MemberSuspended", tag: "member:m1", payload: "suspended"));
            }
        };
        var projector = CreateCopyMemberBookProjector();
        using var harness = new ChainHarness<ChainCompositeState>(store, projector);

        var (request, response) = await harness.LoadAsync(TagsOf("copy:c1"), checkChainConflicts: true, TestContext.Current.CancellationToken);

        Assert.Null(request.Exception);
        Assert.True(response.IsChainConflict);
        Assert.Null(response.State);
        Assert.Equal(default, response.Metadata);
        Assert.Equal(new EventPosition(1), response.HighWatermark);
        Assert.Equal(2, store.ReadCalls.Count);
        Assert.Equal(ExpectedQuery(("CopyLent", "copy:c1"), ("MemberSuspended", "member:m1")), response.AccumulatedQuery);
    }

    [Fact]
    public async Task LoadState_QueryChain_IgnoresWatermarkAndConflictDetection()
    {
        var store = new RecordingEventStore(
        [
            CreateEvent(1, "CopyLent", tag: "copy:c1", payload: "m1")
        ]);
        store.OnRead = (readIndex, _) =>
        {
            if (readIndex == 2)
            {
                store.AddEvent(CreateEvent(2, "MemberSuspended", tag: "member:m1", payload: "suspended"));
            }
        };
        var projector = CreateCopyMemberBookProjector();
        using var harness = new ChainHarness<ChainCompositeState>(store, projector);

        var (request, response) = await harness.LoadAsync(TagsOf("copy:c1"), checkChainConflicts: false, TestContext.Current.CancellationToken);

        Assert.Null(request.Exception);
        Assert.False(response.IsChainConflict);
        Assert.NotNull(response.State);
        Assert.NotNull(response.State.Member);
        Assert.Null(response.HighWatermark);
        Assert.Equal(new EventPosition(2), response.Metadata.Position);
        Assert.Equal(ExpectedQuery(("CopyLent", "copy:c1"), ("MemberSuspended", "member:m1")), response.AccumulatedQuery);
    }

    [Fact]
    public async Task LoadState_ChainBypassesCacheAndProjectionStoreAndDoesNotPersistCompositeState()
    {
        var store = new RecordingEventStore([CreateEvent(1, "CopyLent", tag: "copy:c1", payload: "m1")]);
        var projectionStore = new StubProjectionStore();
        projectionStore.Seed(new Projection
        {
            Id = new ProjectionId(new ProjectorId("Chain"), new IdSpan("cached")),
            Position = new EventPosition(10),
            Timestamp = DateTimeOffset.UtcNow,
            Payload = new ChainCompositeState()
        });
        var projector = CreateCopyMemberBookProjector();
        using var harness = new ChainHarness<ChainCompositeState>(store, projector, projectionStore);
        harness.SeedCache(new Projection
        {
            Id = new ProjectionId(new ProjectorId("Chain"), new IdSpan("cached")),
            Position = new EventPosition(10),
            Timestamp = DateTimeOffset.UtcNow,
            Payload = new ChainCompositeState()
        });

        var (_, response) = await harness.LoadAsync(TagsOf("copy:c1"), checkChainConflicts: true, TestContext.Current.CancellationToken);

        Assert.NotNull(response.State);
        Assert.Equal(0, projectionStore.LoadCallCount);
        Assert.Empty(projectionStore.SavedSingle);
        Assert.Empty(projectionStore.SavedBatches);

        Assert.True(harness.StateManager.SaveStateBlock.Post(new SaveStateRequest<ChainCompositeState>(
            response.State!,
            response.LoadRequest.ProjectionId,
            new StateMetadata(new EventPosition(20), DateTimeOffset.UtcNow, StateStatus.Created))));
        await Task.Delay(100, TestContext.Current.CancellationToken);
        harness.TimeProvider.FireTimers();
        await Task.Delay(50, TestContext.Current.CancellationToken);

        Assert.Empty(projectionStore.SavedSingle);
        Assert.Empty(projectionStore.SavedBatches);
    }

    static DelegateChainProjector<ChainCompositeState> CreateCopyMemberBookProjector() =>
        new(
            stageCount: 3,
            getStageQuery: static (stage, tags, state) => stage switch
            {
                1 => ExpectedQuery(("CopyLent", ReadCommandTag(tags, "copy"))),
                2 => state?.Copy?.BorrowerId is { Length: > 0 } borrowerId
                    ? ExpectedQuery(("MemberSuspended", $"member:{borrowerId}"))
                    : default,
                3 => state?.Copy?.BookIds is { Count: > 0 } bookIds
                    ? new DcbQuery([.. bookIds.Select(static id => Item("BookReserved", $"book:{id}"))])
                    : default,
                _ => throw new ArgumentOutOfRangeException(nameof(stage))
            },
            projectInitial: static (stage, evt) => stage switch
            {
                1 => new CopyStageState(evt.Event.Tags[0].Value, ParseBorrower(evt), ParseBooks(evt), 1),
                2 => new MemberStageState(evt.Event.Tags[0].Value, (string)evt.Event.Payload == "suspended", 1),
                3 => new BookStageState((string)evt.Event.Payload, [evt.Event.Tags[0].Value], 1),
                _ => throw new ArgumentOutOfRangeException(nameof(stage))
            },
            projectNext: static (stage, state, evt) => stage switch
            {
                1 => state is CopyStageState copy
                    ? copy with { Count = copy.Count + 1 }
                    : throw new InvalidOperationException(),
                2 => state is MemberStageState member
                    ? member with { Count = member.Count + 1 }
                    : throw new InvalidOperationException(),
                3 => state is BookStageState book
                    ? book with
                    {
                        Count = book.Count + 1,
                        Tags = [.. book.Tags, evt.Event.Tags[0].Value]
                    }
                    : throw new InvalidOperationException(),
                _ => throw new ArgumentOutOfRangeException(nameof(stage))
            },
            composeState: static states => states.Any(static x => x is not null)
                ? new ChainCompositeState
                {
                    Copy = states[0] as CopyStageState,
                    Member = states[1] as MemberStageState,
                    Book = states[2] as BookStageState
                }
                : null,
            projectCompositeInitial: static _ => new ChainCompositeState { Copy = new CopyStageState("copy:c1", "m1", [], 1) },
            projectCompositeNext: static (state, _) => state);

    static DelegateChainProjector<MultiLevelCompositeState> CreateMultiLevelProjector() =>
        new(
            stageCount: 3,
            getStageQuery: static (stage, tags, state) => stage switch
            {
                1 => ExpectedQuery(("Level1", ReadCommandTag(tags, "root"))),
                2 => state?.Level1?.Next is { } next ? ExpectedQuery(("Level2", $"level2:{next}")) : default,
                3 => state?.Level2?.Next is { } next ? ExpectedQuery(("Level3", $"level3:{next}")) : default,
                _ => throw new ArgumentOutOfRangeException(nameof(stage))
            },
            projectInitial: static (stage, evt) => stage switch
            {
                1 => new LevelState((string)evt.Event.Payload),
                2 => new LevelState((string)evt.Event.Payload),
                3 => new LevelState((string)evt.Event.Payload),
                _ => throw new ArgumentOutOfRangeException(nameof(stage))
            },
            projectNext: static (_, state, evt) => state is LevelState level ? level with { Value = (string)evt.Event.Payload } : throw new InvalidOperationException(),
            composeState: static states => states.Any(static x => x is not null)
                ? new MultiLevelCompositeState
                {
                    Level1 = states[0] as LevelState,
                    Level2 = states[1] as LevelState,
                    Level3 = states[2] as LevelState
                }
                : null);

    static DelegateChainProjector<DerivedTagCompositeState> CreateDerivedTagChangeProjector() =>
        new(
            stageCount: 2,
            getStageQuery: static (stage, tags, state) => stage switch
            {
                1 => BuildCopyQuery(tags, state),
                2 => state?.Copy?.TagValue is { } tagValue
                    ? ExpectedQuery(("MemberChanged", $"derived:{tagValue}"))
                    : default,
                _ => throw new ArgumentOutOfRangeException(nameof(stage))
            },
            projectInitial: static (stage, evt) => stage switch
            {
                1 => new CopyTagState((string)evt.Event.Payload, 1),
                2 => new MemberTagState((string)evt.Event.Payload, 1),
                _ => throw new ArgumentOutOfRangeException(nameof(stage))
            },
            projectNext: static (stage, state, evt) => stage switch
            {
                1 => state is CopyTagState copy
                    ? copy with { TagValue = (string)evt.Event.Payload, Count = copy.Count + 1 }
                    : throw new InvalidOperationException(),
                2 => state is MemberTagState member
                    ? member with { NextTag = (string)evt.Event.Payload, Count = member.Count + 1 }
                    : throw new InvalidOperationException(),
                _ => throw new ArgumentOutOfRangeException(nameof(stage))
            },
            composeState: static states => states.Any(static x => x is not null)
                ? new DerivedTagCompositeState
                {
                    Copy = states[0] as CopyTagState,
                    Member = states[1] as MemberTagState
                }
                : null);

    static DcbQuery BuildCopyQuery(Tags tags, DerivedTagCompositeState? state)
    {
        var query = ExpectedQuery(("CopyLent", ReadCommandTag(tags, "copy")));

        if (state?.Member?.NextTag is { } nextTag && nextTag != "done")
        {
            query = query.Or(Item("CopyLent", $"copy:{nextTag}"));
        }

        return query;
    }

    static string ReadCommandTag(Tags tags, string name)
    {
        var prefix = name + ":";

        foreach (var tag in tags)
        {
            if (tag.Value.StartsWith(prefix, StringComparison.Ordinal))
            {
                return tag.Value;
            }
        }

        throw new ArgumentException($"Missing tag {name}", nameof(tags));
    }

    static string? ParseBorrower(DcbEventSequenced evt)
    {
        var parts = ((string)evt.Event.Payload).Split('|');
        return parts[0].Length > 0 ? parts[0] : null;
    }

    static List<string> ParseBooks(DcbEventSequenced evt)
    {
        var parts = ((string)evt.Event.Payload).Split('|');
        return parts.Length > 1 && parts[1].Length > 0 ? [.. parts[1].Split(',')] : [];
    }

    static Tags TagsOf(params string[] tags) => new([.. tags.Select(static x => new Tag(x))]);

    static DcbQueryItem Item(string eventType, string? tag = null) =>
        tag is null
            ? new DcbQueryItem(new EventTypes(new EventType[] { eventType }), default)
            : new DcbQueryItem(new EventTypes(new EventType[] { eventType }), new Tags(new Tag[] { tag }));

    static DcbQuery ExpectedQuery(params (string EventType, string Tag)[] items) =>
        new([.. items.Select(static item => Item(item.EventType, item.Tag))]);

    static DcbEventSequenced CreateEvent(ulong position, string eventType, string tag, object payload) =>
        new(
            new EventPosition(position),
            DateTimeOffset.UnixEpoch.AddSeconds(position),
            new DcbEvent
            {
                EventType = new EventType(eventType),
                Tags = new Tags(new Tag[] { tag }),
                Payload = payload
            });

    sealed record CopyStageState(string? CopyId, string? BorrowerId, List<string>? BookIds, int Count)
    {
        public IReadOnlyList<string> Tags => BookIds ?? [];
    }

    sealed record MemberStageState(string? MemberTag, bool IsSuspended, int Count);

    sealed record BookStageState(string? BookTag, IReadOnlyList<string> Tags, int Count);

    sealed record ChainCompositeState
    {
        public CopyStageState? Copy { get; init; }
        public MemberStageState? Member { get; init; }
        public BookStageState? Book { get; init; }
    }

    sealed record LevelState(string? Value)
    {
        public string? Next => Value;
    }

    sealed record MultiLevelCompositeState
    {
        public LevelState? Level1 { get; init; }
        public LevelState? Level2 { get; init; }
        public LevelState? Level3 { get; init; }
    }

    sealed record CopyTagState(string? TagValue, int Count);

    sealed record MemberTagState(string? NextTag, int Count);

    sealed record DerivedTagCompositeState
    {
        public CopyTagState? Copy { get; init; }
        public MemberTagState? Member { get; init; }
    }

    sealed record LimitState(int Count);

    sealed class DelegateChainProjector<TState>(
        int stageCount,
        Func<int, Tags, TState?, DcbQuery> getStageQuery,
        Func<int, DcbEventSequenced, object> projectInitial,
        Func<int, object, DcbEventSequenced, object> projectNext,
        Func<object?[], TState?> composeState,
        Func<DcbEventSequenced, TState>? projectCompositeInitial = null,
        Func<TState, DcbEventSequenced, TState>? projectCompositeNext = null) : IProjectorProxy<TState>, IChainProjectorProxy<TState>
        where TState : notnull
    {
        public bool IsChained => true;

        public int StageCount => stageCount;

        public ProjectorId ProjectorId => new("ChainTest");

        public bool InMemoryOnly => false;

        public ProjectionId ProjectionId { get; } = new(new ProjectorId("ChainTest"), new IdSpan("default"));

        public DcbQuery GetQuery(Tags tags) => default;

        public ProjectionId GetProjectionId(Tags tags) => ProjectionId;

        public TState Project(DcbEventSequenced domainEvent) =>
            projectCompositeInitial is not null ? projectCompositeInitial(domainEvent) : throw new NotSupportedException();

        public TState Project(TState state, DcbEventSequenced domainEvent) =>
            projectCompositeNext is not null ? projectCompositeNext(state, domainEvent) : throw new NotSupportedException();

        public DcbQuery GetStageQuery(int stage, Tags commandTags, TState? state) => getStageQuery(stage, commandTags, state);

        public object ProjectStageInitial(int stage, DcbEventSequenced domainEvent) => projectInitial(stage, domainEvent);

        public object ProjectStage(int stage, object state, DcbEventSequenced domainEvent) => projectNext(stage, state, domainEvent);

        public TState? ComposeState(object?[] stageStates) => composeState(stageStates);
    }

    sealed class ChainHarness<TState> : IDisposable
        where TState : notnull
    {
        readonly SaveProjectionBlock _saveProjectionBlock;

        public ChainHarness(
            IEventStore eventStore,
            IProjectorProxy<TState> projector,
            StubProjectionStore? projectionStore = null,
            Filin.Storage.DataFlow.IAppendEventsBlock? appendEventsBlock = null)
        {
            EventStore = eventStore;
            ProjectionStore = projectionStore;
            TimeProvider = new ManualTimeProvider();
            Cache = new LRUCache<ProjectionId, Task<Projection?>>(100, TimeSpan.FromMinutes(1));
            _saveProjectionBlock = new SaveProjectionBlock(NullLoggerFactory.Instance, projectionStore, TimeProvider);
            StateManager = new StateManager<TState>(
                eventStore,
                appendEventsBlock ?? new StubAppendEventsBlock(),
                projector,
                Cache,
                _saveProjectionBlock,
                projectionStore);
        }

        public IEventStore EventStore { get; }

        public StubProjectionStore? ProjectionStore { get; }

        public ManualTimeProvider TimeProvider { get; }

        public LRUCache<ProjectionId, Task<Projection?>> Cache { get; }

        public StateManager<TState> StateManager { get; }

        public void SeedCache(Projection projection) =>
            Cache.Set(projection.Id, Task.FromResult<Projection?>(projection));

        public async Task<(TestChainLoadStateRequest<TState> Request, LoadStateResponse<TState> Response)> LoadAsync(
            Tags tags,
            bool checkChainConflicts,
            CancellationToken cancellationToken)
        {
            var request = new TestChainLoadStateRequest<TState>(
                new ProjectionId(new ProjectorId("ChainTest"), new IdSpan("default")),
                default,
                tags,
                checkChainConflicts,
                cancellationToken);
            using var link = StateManager.LoadStateBlock.LinkTo(new ActionBlock<LoadStateResponse<TState>>(response =>
            {
                if (ReferenceEquals(response.LoadRequest, request))
                {
                    request.SetResponse(response);
                }
            }));
            Assert.True(StateManager.LoadStateBlock.Post(request));
            var response = await request.ResponseTask.WaitAsync(TimeSpan.FromSeconds(5), cancellationToken);
            return (request, response);
        }

        public void Dispose()
        {
            StateManager.Dispose();
            _saveProjectionBlock.Dispose();
        }
    }

    sealed class TestChainLoadStateRequest<TState>(
        ProjectionId projectionId,
        DcbQuery query,
        Tags tags,
        bool checkChainConflicts,
        CancellationToken cancellationToken) : LoadStateRequest<TState>(projectionId, query)
        where TState : notnull
    {
        readonly TaskCompletionSource<LoadStateResponse<TState>> _response = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public override CancellationToken CancellationToken => cancellationToken;

        public override Tags Tags => tags;

        public override bool CheckChainConflicts => checkChainConflicts;

        public Exception? Exception { get; private set; }

        public Task<LoadStateResponse<TState>> ResponseTask => _response.Task;

        public void SetResponse(LoadStateResponse<TState> response) => _ = _response.TrySetResult(response);

        public override bool TrySetCanceled(CancellationToken cancellationToken) => true;

        public override bool TrySetException(Exception exception)
        {
            Exception = exception;
            return true;
        }
    }

    sealed class RecordingEventStore : IEventStore
    {
        readonly List<DcbEventSequenced> _events;
        readonly Lock _lock = new();

        public RecordingEventStore(IEnumerable<DcbEventSequenced>? events = null)
        {
            _events = events?.ToList() ?? [];
        }

        public Action<int, DcbQuery>? OnRead { get; set; }

        public bool ReverseResults { get; set; }

        public List<ReadCallInfo> ReadCalls { get; } = [];

        public void AddEvent(DcbEventSequenced @event)
        {
            lock (_lock)
            {
                _events.Add(@event);
            }
        }

        public async Task<ReadResult> ReadWithCheckpointAsync(DcbQuery query, EventPosition after, CancellationToken cancellationToken)
        {
            await Task.CompletedTask;
            cancellationToken.ThrowIfCancellationRequested();

            var readIndex = ReadCalls.Count + 1;
            OnRead?.Invoke(readIndex, query);

            List<DcbEventSequenced> snapshot;

            lock (_lock)
            {
                snapshot = [.. _events];
            }

            var checkpoint = default(EventPosition);

            foreach (var @event in snapshot)
            {
                if (@event.Position > checkpoint)
                {
                    checkpoint = @event.Position;
                }
            }

            var matched = snapshot
                .Where(@event => @event.Position > after && query.MatchesEvent(@event.Event))
                .ToList();

            if (ReverseResults)
            {
                matched.Reverse();
            }

            ReadCalls.Add(new ReadCallInfo(query, after, matched, checkpoint));
            return new ReadResult(matched, checkpoint);
        }

        public async IAsyncEnumerable<DcbEventSequenced> ReadAsync(DcbQuery query, EventPosition after)
        {
            await Task.CompletedTask;
            List<DcbEventSequenced> snapshot;

            lock (_lock)
            {
                snapshot = [.. _events];
            }

            foreach (var @event in snapshot)
            {
                if (@event.Position > after && query.MatchesEvent(@event.Event))
                {
                    yield return @event;
                }
            }
        }

        public IAsyncEnumerable<DcbEventSequenced> Subscribe(DcbQuery query, EventPosition after) => ReadAsync(query, after);

        public Task<AppendResult> AppendAsync(DcbEvent dcbEvent, AppendCondition appendCondition, CancellationToken cancellationToken) =>
            AppendAsync([dcbEvent], appendCondition, cancellationToken);

        public async Task<AppendResult> AppendAsync(IEnumerable<DcbEvent> dcbEvents, AppendCondition appendCondition, CancellationToken cancellationToken)
        {
            await Task.CompletedTask;
            cancellationToken.ThrowIfCancellationRequested();

            lock (_lock)
            {
                if (_events.Any(e => e.Position > appendCondition.After && appendCondition.FailIfEventsMatch.MatchesEvent(e.Event)))
                {
                    return AppendResult.Conflict;
                }

                var position = _events.Count > 0 ? _events.Max(static e => e.Position.Value) : 0;
                var appended = new List<DcbEventSequenced>();

                foreach (var evt in dcbEvents)
                {
                    position++;
                    var sequenced = new DcbEventSequenced(
                        new EventPosition(position),
                        DateTimeOffset.UtcNow,
                        evt);
                    _events.Add(sequenced);
                    appended.Add(sequenced);
                }

                return new AppendResult(appended);
            }
        }
    }

    sealed record ReadCallInfo(DcbQuery Query, EventPosition After, IReadOnlyList<DcbEventSequenced> Events, EventPosition Checkpoint);
}
