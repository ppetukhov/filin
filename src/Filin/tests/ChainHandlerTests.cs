using Filin.Internal;
using Filin.Storage;

namespace Filin.Tests;

public partial class ChainStateManagerTests
{
    [Fact]
    public async Task ExecuteAsync_ChainCommand_SingleAppendUsesAccumulatedUnionAndCheckpoint()
    {
        var store = new RecordingEventStore(
        [
            CreateEvent(1, "CopyLent", tag: "copy:c1", payload: "m1"),
            CreateEvent(3, "MemberSuspended", tag: "member:m1", payload: "suspended")
        ]);
        var appendBlock = new TestAppendEventsBlock(store);
        var projector = CreateCopyMemberBookProjector();
        using var harness = new ChainHarness<ChainCompositeState>(store, projector, appendEventsBlock: appendBlock);
        var deciderCalls = 0;
        var deciderWithoutStateCalls = 0;
        var decider = new DelegateDeciderProxy<ChainTestCommand, ChainCompositeState>(
            decideWithoutState: _ =>
            {
                deciderWithoutStateCalls++;
                return DecideResult.Failure("NO_STATE", "No state.");
            },
            decideWithState: (_, state) =>
            {
                deciderCalls++;
                Assert.False(string.IsNullOrEmpty(state.Copy?.BorrowerId));
                return DecideResult.Success(CreateChainEvent("CopyLent"));
            });
        using var handler = new CommandHandler<ChainTestCommand, ChainCompositeState>(decider, harness.StateManager);

        var result = await handler.ExecuteAsync(new ChainTestCommand(), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.State);
        Assert.Equal(1, deciderCalls);
        Assert.Equal(0, deciderWithoutStateCalls);
        Assert.Equal(1, appendBlock.AttemptCount);
        var condition = Assert.Single(appendBlock.Conditions);
        Assert.Equal(
            ExpectedQuery(("CopyLent", "copy:c1"), ("MemberSuspended", "member:m1")),
            condition.FailIfEventsMatch);
        Assert.Equal(new EventPosition(3), condition.After);
        Assert.False(Assert.Single(appendBlock.BatchRequests));
        Assert.Single(Assert.Single(appendBlock.Requests));
    }

    [Fact]
    public async Task ExecuteAsync_ChainCommand_MultiEventAppendUsesAccumulatedUnionAndCheckpoint()
    {
        var store = new RecordingEventStore(
        [
            CreateEvent(1, "CopyLent", tag: "copy:c1", payload: "m1"),
            CreateEvent(3, "MemberSuspended", tag: "member:m1", payload: "suspended")
        ]);
        var appendBlock = new TestAppendEventsBlock(store);
        var projector = CreateCopyMemberBookProjector();
        using var harness = new ChainHarness<ChainCompositeState>(store, projector, appendEventsBlock: appendBlock);
        var decider = new DelegateDeciderProxy<ChainTestCommand, ChainCompositeState>(
            decideWithState: (_, _) => new DecideResult(CreateChainEvent("CopyLent"), [CreateChainEvent("CopyLent"), CreateChainEvent("CopyLent")]));
        using var handler = new CommandHandler<ChainTestCommand, ChainCompositeState>(decider, harness.StateManager);

        var result = await handler.ExecuteAsync(new ChainTestCommand(), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var condition = Assert.Single(appendBlock.Conditions);
        Assert.Equal(
            ExpectedQuery(("CopyLent", "copy:c1"), ("MemberSuspended", "member:m1")),
            condition.FailIfEventsMatch);
        Assert.Equal(new EventPosition(3), condition.After);
        Assert.True(Assert.Single(appendBlock.BatchRequests));
        Assert.Equal(3, Assert.Single(appendBlock.Requests).Count);
    }

    [Fact]
    public async Task ExecuteAsync_ChainCommand_WhenCompositeStateIsNull_UsesDecideWithoutState()
    {
        var store = new RecordingEventStore();
        var appendBlock = new TestAppendEventsBlock(store);
        var projector = CreateCopyMemberBookProjector();
        using var harness = new ChainHarness<ChainCompositeState>(store, projector, appendEventsBlock: appendBlock);
        var withStateCalls = 0;
        var withoutStateCalls = 0;
        var decider = new DelegateDeciderProxy<ChainTestCommand, ChainCompositeState>(
            decideWithoutState: _ =>
            {
                withoutStateCalls++;
                return DecideResult.Success(CreateChainEvent("CopyLent"));
            },
            decideWithState: (_, _) =>
            {
                withStateCalls++;
                return DecideResult.Failure("UNEXPECTED", "Unexpected state.");
            });
        using var handler = new CommandHandler<ChainTestCommand, ChainCompositeState>(decider, harness.StateManager);

        var result = await handler.ExecuteAsync(new ChainTestCommand(), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, withoutStateCalls);
        Assert.Equal(0, withStateCalls);
        var condition = Assert.Single(appendBlock.Conditions);
        Assert.Equal(ExpectedQuery(("CopyLent", "copy:c1")), condition.FailIfEventsMatch);
        Assert.Equal(default, condition.After);
    }

    [Fact]
    public async Task ExecuteAsync_ChainCommand_EarlyConflictSkipsDeciderAndRetriesWithNewCheckpoint()
    {
        var store = new RecordingEventStore(
        [
            CreateEvent(1, "CopyLent", tag: "copy:c1", payload: "m1")
        ]);
        store.OnRead = (_, query) =>
        {
            if (query.Equals(ExpectedQuery(("MemberSuspended", "member:m1"))) &&
                store.ReadCalls.Count == 1)
            {
                store.AddEvent(CreateEvent(2, "MemberSuspended", tag: "member:m1", payload: "suspended"));
            }
        };
        var appendBlock = new TestAppendEventsBlock(store);
        var projector = CreateCopyMemberBookProjector();
        using var harness = new ChainHarness<ChainCompositeState>(store, projector, appendEventsBlock: appendBlock);
        var deciderCalls = 0;
        var decider = new DelegateDeciderProxy<ChainTestCommand, ChainCompositeState>(
            decideWithState: (_, state) =>
            {
                deciderCalls++;
                Assert.Equal("m1", state.Copy?.BorrowerId);
                Assert.NotNull(state.Member);
                return DecideResult.Success(CreateChainEvent("CopyLent"));
            });
        using var handler = new CommandHandler<ChainTestCommand, ChainCompositeState>(decider, harness.StateManager);

        var result = await handler.ExecuteAsync(new ChainTestCommand(), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, deciderCalls);
        Assert.Equal(1, appendBlock.AttemptCount);
        Assert.Equal(4, store.ReadCalls.Count);
        var condition = Assert.Single(appendBlock.Conditions);
        Assert.Equal(
            ExpectedQuery(("CopyLent", "copy:c1"), ("MemberSuspended", "member:m1")),
            condition.FailIfEventsMatch);
        Assert.Equal(new EventPosition(2), condition.After);
    }

    [Fact]
    public async Task ExecuteAsync_ChainCommand_WhenRetryBlockCompleted_ThrowsSystemTooBusy()
    {
        var store = new RecordingEventStore(
        [
            CreateEvent(1, "CopyLent", tag: "copy:c1", payload: "m1")
        ]);
        var appendBlock = new TestAppendEventsBlock(store);
        var projector = CreateCopyMemberBookProjector();
        using var harness = new ChainHarness<ChainCompositeState>(store, projector, appendEventsBlock: appendBlock);
        store.OnRead = (readIndex, _) =>
        {
            if (readIndex == 2)
            {
                harness.StateManager.LoadStateBlock.Complete();
                store.AddEvent(CreateEvent(2, "MemberSuspended", tag: "member:m1", payload: "suspended"));
            }
        };
        var decider = new DelegateDeciderProxy<ChainTestCommand, ChainCompositeState>(
            decideWithState: (_, _) => DecideResult.Success(CreateChainEvent("CopyLent")));
        using var handler = new CommandHandler<ChainTestCommand, ChainCompositeState>(decider, harness.StateManager);

        var exception = await Assert.ThrowsAsync<MediatorException>(() =>
            handler.ExecuteAsync(new ChainTestCommand(), TestContext.Current.CancellationToken));

        Assert.Equal("System too busy", exception.Message);
        Assert.Equal(0, appendBlock.AttemptCount);
    }

    [Fact]
    public async Task ExecuteAsync_ChainCommand_WhenEarlyConflictsExceedLimit_ThrowsTooManyConflictsWithoutDeciderOrAppend()
    {
        var store = new RecordingEventStore(
        [
            CreateEvent(1, "CopyLent", tag: "copy:c1", payload: "m1")
        ]);
        var nextConcurrentPosition = 2UL;
        store.OnRead = (_, query) =>
        {
            if (query.Equals(ExpectedQuery(("MemberSuspended", "member:m1"))))
            {
                var position = nextConcurrentPosition++;
                store.AddEvent(CreateEvent(position, "MemberSuspended", tag: "member:m1", payload: "suspended"));
            }
        };
        var appendBlock = new TestAppendEventsBlock(store);
        var projector = CreateCopyMemberBookProjector();
        using var harness = new ChainHarness<ChainCompositeState>(store, projector, appendEventsBlock: appendBlock);
        var deciderCalls = 0;
        var decider = new DelegateDeciderProxy<ChainTestCommand, ChainCompositeState>(
            decideWithState: (_, _) =>
            {
                deciderCalls++;
                return DecideResult.Success(CreateChainEvent("CopyLent"));
            },
            decideWithoutState: _ =>
            {
                deciderCalls++;
                return DecideResult.Success(CreateChainEvent("CopyLent"));
            });
        using var handler = new CommandHandler<ChainTestCommand, ChainCompositeState>(decider, harness.StateManager);

        var exception = await Assert.ThrowsAsync<MediatorException>(() =>
            handler.ExecuteAsync(new ChainTestCommand(), TestContext.Current.CancellationToken));

        Assert.Equal("Too many conflicts", exception.Message);
        Assert.Equal(0, deciderCalls);
        Assert.Equal(0, appendBlock.AttemptCount);
        Assert.Equal(20, store.ReadCalls.Count);
    }

    [Fact]
    public async Task ExecuteAsync_ChainCommand_WhenNineEarlyConflictsThenSuccess_RetriesAndSucceeds()
    {
        var store = new RecordingEventStore(
        [
            CreateEvent(1, "CopyLent", tag: "copy:c1", payload: "m1")
        ]);
        var nextConcurrentPosition = 2UL;
        var conflictsRemaining = 9;
        store.OnRead = (_, query) =>
        {
            if (query.Equals(ExpectedQuery(("MemberSuspended", "member:m1"))) && conflictsRemaining > 0)
            {
                conflictsRemaining--;
                var position = nextConcurrentPosition++;
                store.AddEvent(CreateEvent(position, "MemberSuspended", tag: "member:m1", payload: "suspended"));
            }
        };
        var appendBlock = new TestAppendEventsBlock(store);
        var projector = CreateCopyMemberBookProjector();
        using var harness = new ChainHarness<ChainCompositeState>(store, projector, appendEventsBlock: appendBlock);
        var deciderCalls = 0;
        var decider = new DelegateDeciderProxy<ChainTestCommand, ChainCompositeState>(
            decideWithState: (_, state) =>
            {
                deciderCalls++;
                Assert.NotNull(state.Member);
                return DecideResult.Success(CreateChainEvent("CopyLent"));
            });
        using var handler = new CommandHandler<ChainTestCommand, ChainCompositeState>(decider, harness.StateManager);

        var result = await handler.ExecuteAsync(new ChainTestCommand(), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, deciderCalls);
        Assert.Equal(1, appendBlock.AttemptCount);
        Assert.Equal(20, store.ReadCalls.Count);
        var condition = Assert.Single(appendBlock.Conditions);
        Assert.Equal(
            ExpectedQuery(("CopyLent", "copy:c1"), ("MemberSuspended", "member:m1")),
            condition.FailIfEventsMatch);
        Assert.Equal(new EventPosition(10), condition.After);
    }

    [Fact]
    public async Task QueryAsync_ChainQuery_ReturnsCompositeStateWithoutAppend()
    {
        var store = new RecordingEventStore(
        [
            CreateEvent(1, "CopyLent", tag: "copy:c1", payload: "m1"),
            CreateEvent(3, "MemberSuspended", tag: "member:m1", payload: "suspended")
        ]);
        var appendBlock = new TestAppendEventsBlock(store);
        var projector = CreateCopyMemberBookProjector();
        using var harness = new ChainHarness<ChainCompositeState>(store, projector, appendEventsBlock: appendBlock);
        using var handler = new QueryHandler<ChainTestQuery, ChainCompositeState>(harness.StateManager);

        var state = await handler.QueryAsync(new ChainTestQuery(), TestContext.Current.CancellationToken);

        Assert.NotNull(state);
        Assert.Equal("m1", state.Copy?.BorrowerId);
        Assert.Equal("member:m1", state.Member?.MemberTag);
        Assert.Equal(0, appendBlock.AttemptCount);
    }

    [Fact]
    public async Task ExecuteAsync_ChainCommand_WhenNoStageQueriesArePending_UsesMetadataPositionInAppendCondition()
    {
        var store = new RecordingEventStore();
        var appendBlock = new TestAppendEventsBlock(store);
        var projector = new DelegateChainProjector<ChainCompositeState>(
            stageCount: 1,
            getStageQuery: static (_, _, _) => default,
            projectInitial: static (_, _) => new CopyStageState(null, null, null, 1),
            projectNext: static (_, state, _) => state,
            composeState: static _ => null,
            projectCompositeInitial: static _ => new ChainCompositeState(),
            projectCompositeNext: static (state, _) => state);
        using var harness = new ChainHarness<ChainCompositeState>(store, projector, appendEventsBlock: appendBlock);
        var decider = new DelegateDeciderProxy<ChainTestCommand, ChainCompositeState>(
            decideWithoutState: _ => DecideResult.Success(CreateChainEvent("CopyLent")));
        using var handler = new CommandHandler<ChainTestCommand, ChainCompositeState>(decider, harness.StateManager);

        var result = await handler.ExecuteAsync(new ChainTestCommand(), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        var condition = Assert.Single(appendBlock.Conditions);
        Assert.Equal(default, condition.FailIfEventsMatch);
        Assert.Equal(default, condition.After);
        Assert.Empty(store.ReadCalls);
    }

    [Fact]
    public async Task ExecuteAsync_WhenCanceled_DropsCompletedLoadResponse()
    {
        var store = new RecordingEventStore();
        var projector = CreateCopyMemberBookProjector();
        using var harness = new ChainHarness<ChainCompositeState>(store, projector);
        var decider = new DelegateDeciderProxy<ChainTestCommand, ChainCompositeState>(
            decideWithState: (_, _) => DecideResult.Success(CreateChainEvent("CopyLent")));
        using var handler = new CommandHandler<ChainTestCommand, ChainCompositeState>(decider, harness.StateManager);
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        _ = await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            handler.ExecuteAsync(new ChainTestCommand(), cts.Token));

        await Task.Delay(100, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task ExecuteAsync_NonChainCommand_PreservesBaseQueryAndMetadataPositionCondition()
    {
        var baseQuery = ExpectedQuery(("TestEventType", "test:existing"));
        var store = new StubEventStore(
        [
            new DcbEventSequenced(
                new EventPosition(5),
                DateTimeOffset.UnixEpoch,
                new DcbEvent
                {
                    EventType = new EventType("TestEventType"),
                    Tags = new Tags(new Tag[] { new Tag("test:existing") }),
                    Payload = new TestState(1)
                })
        ]);
        var appendBlock = new TestAppendEventsBlock(store);
        var projectorForManager = new DelegateProjectorProxy<TestState>(
            projectionId: new ProjectionId(new ProjectorId("NonChain"), new IdSpan("existing")),
            queryFactory: _ => baseQuery,
            projectInitial: _ => new TestState(1),
            projectNext: (state, _) => state with { Count = state.Count + 1 });
        using var saveBlock = new SaveProjectionBlock(Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance, null, new ManualTimeProvider());
        using var stateManager = new StateManager<TestState>(
            store,
            appendBlock,
            projectorForManager,
            new LRUCache<ProjectionId, Task<Projection?>>(100, TimeSpan.FromMinutes(1)),
            saveBlock,
            null);
        var decider = new DelegateDeciderProxy<TestCommand, TestState>(
            decideWithoutState: _ => DecideResult.Success(new DcbEvent
            {
                EventType = new EventType("TestEventType"),
                Payload = new TestState(2)
            }));
        using var handler = new CommandHandler<TestCommand, TestState>(decider, stateManager);

        var result = await handler.ExecuteAsync(new TestCommand("existing"), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, appendBlock.AttemptCount);
        var condition = Assert.Single(appendBlock.Conditions);
        Assert.Equal(baseQuery, condition.FailIfEventsMatch);
        Assert.Equal(new EventPosition(5), condition.After);
    }

    static DcbEvent CreateChainEvent(string eventType) => new()
    {
        EventType = new EventType(eventType),
        Tags = new Tags(new Tag[] { new Tag("copy:c1") }),
        Payload = "m1"
    };

    sealed record ChainTestCommand : ICommand<ChainCompositeState>
    {
        public Tags GetTags() => TagsOf("copy:c1");
    }

    sealed record ChainTestQuery : IQuery<ChainCompositeState>
    {
        public Tags GetTags() => TagsOf("copy:c1");
    }
}
