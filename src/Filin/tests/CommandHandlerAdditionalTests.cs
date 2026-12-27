using Filin.Internal;
using Filin.Storage;
using Filin.Storage.DataFlow;

namespace Filin.Tests;

public class CommandHandlerAdditionalTests
{
    [Fact]
    public async Task ExecuteAsync_WhenDeciderProducesSingleEvent_ShouldAppendReturnStateAndSaveProjection()
    {
        var projectionStore = new StubProjectionStore();
        using var harness = new StateManagerHarness(projectionStore: projectionStore);
        var decider = new DelegateDeciderProxy<TestCommand, TestState>(
            decideWithoutState: _ => DecideResult.Success(CreateEvent()));
        using var handler = new CommandHandler<TestCommand, TestState>(decider, harness.StateManager);

        var result = await handler.ExecuteAsync(new TestCommand("single"), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.State.Count);
        Assert.Equal(1, harness.AppendBlock.AttemptCount);
        var request = Assert.Single(harness.AppendBlock.Requests);
        Assert.Single(request);
        Assert.False(Assert.Single(harness.AppendBlock.BatchRequests));
        var condition = Assert.Single(harness.AppendBlock.Conditions);
        Assert.Equal(default, condition.After);

        var cached = await TestWait.ForCacheAsync(harness.Cache, harness.Projector.ProjectionId);
        Assert.Equal(1, Assert.IsType<TestState>(cached.Payload).Count);
        harness.TimeProvider.FireTimers();
        await TestWait.UntilAsync(() => projectionStore.SavedSingle.Count == 1);
        Assert.Equal(new EventPosition(1), Assert.Single(projectionStore.SavedSingle).Position);
    }

    [Fact]
    public async Task ExecuteAsync_WhenInMemoryOnly_ShouldCacheStateAndNotCallProjectionStore()
    {
        var projectionStore = new StubProjectionStore();
        var projector = StateManagerHarness.CreateProjector(inMemoryOnly: true);
        using var harness = new StateManagerHarness(projectionStore: projectionStore, projector: projector);
        var decider = new DelegateDeciderProxy<TestCommand, TestState>(
            decideWithoutState: _ => DecideResult.Success(CreateEvent()));
        using var handler = new CommandHandler<TestCommand, TestState>(decider, harness.StateManager);

        var result = await handler.ExecuteAsync(new TestCommand("in-memory"), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.State.Count);
        var cached = await TestWait.ForCacheAsync(harness.Cache, projector.ProjectionId);
        Assert.Equal(1, Assert.IsType<TestState>(cached.Payload).Count);
        harness.TimeProvider.FireTimers();
        await Task.Delay(100, TestContext.Current.CancellationToken);
        Assert.Equal(0, projectionStore.LoadCallCount);
        Assert.Empty(projectionStore.SavedSingle);
        Assert.Empty(projectionStore.SavedBatches);
    }

    [Fact]
    public async Task ExecuteAsync_WithExistingState_ShouldUseLoadedPositionInAppendCondition()
    {
        var eventStore = new StubEventStore([CreateSequencedEvent(1)]);
        using var harness = new StateManagerHarness(eventStore);
        var decider = new DelegateDeciderProxy<TestCommand, TestState>(
            decideWithState: (_, _) => DecideResult.Success(CreateEvent()));
        using var handler = new CommandHandler<TestCommand, TestState>(decider, harness.StateManager);

        var result = await handler.ExecuteAsync(new TestCommand("existing"), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.State.Count);
        Assert.Equal(new EventPosition(1), Assert.Single(harness.AppendBlock.Conditions).After);
    }

    [Fact]
    public async Task ExecuteAsync_WhenDeciderProducesMultipleEvents_ShouldUseBatchAppend()
    {
        using var harness = new StateManagerHarness();
        var decider = new DelegateDeciderProxy<TestCommand, TestState>(
            decideWithoutState: _ => new DecideResult(CreateEvent(), [CreateEvent(), CreateEvent()]));
        using var handler = new CommandHandler<TestCommand, TestState>(decider, harness.StateManager);

        var result = await handler.ExecuteAsync(new TestCommand("batch", EventCount: 3), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(3, result.State.Count);
        var request = Assert.Single(harness.AppendBlock.Requests);
        Assert.Equal(3, request.Count);
        Assert.True(Assert.Single(harness.AppendBlock.BatchRequests));
    }

    [Fact]
    public async Task ExecuteAsync_WhenDeciderFailsWithoutState_ShouldReturnFailureWithoutAppending()
    {
        var projectionStore = new StubProjectionStore();
        using var harness = new StateManagerHarness(projectionStore: projectionStore);
        var decider = new DelegateDeciderProxy<TestCommand, TestState>(
            decideWithoutState: _ => DecideResult.Failure("NOT_FOUND", "Not found."));
        using var handler = new CommandHandler<TestCommand, TestState>(decider, harness.StateManager);

        var result = await handler.ExecuteAsync(new TestCommand("missing"), TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal("NOT_FOUND", result.Error.Code);
        Assert.Equal("Not found.", result.Error.Message);
        Assert.Equal(0, harness.AppendBlock.AttemptCount);
        harness.TimeProvider.FireTimers();
        await Task.Delay(50, TestContext.Current.CancellationToken);
        Assert.Empty(projectionStore.SavedSingle);
    }

    [Fact]
    public async Task ExecuteAsync_WhenDeciderFailsAfterStateCreated_ShouldReturnFailureAndNotAppend()
    {
        var eventStore = new StubEventStore([CreateSequencedEvent(1)]);
        var projectionStore = new StubProjectionStore();
        using var harness = new StateManagerHarness(eventStore, projectionStore);
        var decider = new DelegateDeciderProxy<TestCommand, TestState>(
            decideWithState: (_, _) => DecideResult.Failure("RULE_VIOLATION", "Rule violated."));
        using var handler = new CommandHandler<TestCommand, TestState>(decider, harness.StateManager);

        var result = await handler.ExecuteAsync(new TestCommand("rule-failure"), TestContext.Current.CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal("RULE_VIOLATION", result.Error.Code);
        Assert.Equal(0, harness.AppendBlock.AttemptCount);
        var cached = await TestWait.ForCacheAsync(harness.Cache, harness.Projector.ProjectionId);
        Assert.Equal(1, Assert.IsType<TestState>(cached.Payload).Count);
    }

    [Fact]
    public async Task ExecuteAsync_WhenAppendConflicts_ShouldRetryAndSucceed()
    {
        var eventStore = new StubEventStore([CreateSequencedEvent(3)]);
        using var harness = new StateManagerHarness(eventStore);
        var appendBlock = new TestAppendEventsBlock(eventStore, conflictsBeforeSuccess: 1);
        var projector = StateManagerHarness.CreateProjector();
        using var saveBlock = new SaveProjectionBlock(Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance, null, new ManualTimeProvider());
        using var stateManager = new StateManager<TestState>(
            eventStore,
            appendBlock,
            projector,
            new LRUCache<ProjectionId, Task<Projection?>>(100, TimeSpan.FromMinutes(1)),
            saveBlock,
            null);
        var decider = new DelegateDeciderProxy<TestCommand, TestState>(
            decideWithState: (_, _) => DecideResult.Success(CreateEvent()));
        using var handler = new CommandHandler<TestCommand, TestState>(decider, stateManager);

        var result = await handler.ExecuteAsync(new TestCommand("conflict"), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, appendBlock.AttemptCount);
        Assert.All(appendBlock.Conditions, condition => Assert.Equal(new EventPosition(3), condition.After));
    }

    [Fact]
    public async Task ExecuteAsync_WhenConflictsExceedLimit_ShouldFailWithMediatorException()
    {
        using var harness = new StateManagerHarness();
        var appendBlock = new TestAppendEventsBlock(harness.EventStore, conflictsBeforeSuccess: 100);
        var projector = StateManagerHarness.CreateProjector();
        using var saveBlock = new SaveProjectionBlock(Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance, null, new ManualTimeProvider());
        using var stateManager = new StateManager<TestState>(
            harness.EventStore,
            appendBlock,
            projector,
            new LRUCache<ProjectionId, Task<Projection?>>(100, TimeSpan.FromMinutes(1)),
            saveBlock,
            null);
        var decider = new DelegateDeciderProxy<TestCommand, TestState>(
            decideWithoutState: _ => DecideResult.Success(CreateEvent()));
        using var handler = new CommandHandler<TestCommand, TestState>(decider, stateManager);

        var exception = await Assert.ThrowsAsync<MediatorException>(() =>
            handler.ExecuteAsync(new TestCommand("too-many-conflicts"), TestContext.Current.CancellationToken));

        Assert.Equal("Too many conflicts", exception.Message);
        Assert.Equal(10, appendBlock.AttemptCount);
    }

    [Fact]
    public async Task ExecuteAsync_WhenDeciderThrows_ShouldPropagateExceptionWithoutAppending()
    {
        using var harness = new StateManagerHarness();
        var expected = new InvalidOperationException("decider failed");
        var decider = new DelegateDeciderProxy<TestCommand, TestState>(
            decideWithoutState: _ => throw expected);
        using var handler = new CommandHandler<TestCommand, TestState>(decider, harness.StateManager);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.ExecuteAsync(new TestCommand("throwing-decider"), TestContext.Current.CancellationToken));

        Assert.Same(expected, exception);
        Assert.Equal(0, harness.AppendBlock.AttemptCount);
    }

    [Fact]
    public async Task ExecuteAsync_WhenProjectorThrowsWhileApplyingEvent_ShouldPropagateException()
    {
        var projector = StateManagerHarness.CreateProjector(
            projectInitial: _ => throw new InvalidOperationException("projection failed"));
        using var harness = new StateManagerHarness(projector: projector);
        var decider = new DelegateDeciderProxy<TestCommand, TestState>(
            decideWithoutState: _ => DecideResult.Success(CreateEvent()));
        using var handler = new CommandHandler<TestCommand, TestState>(decider, harness.StateManager);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.ExecuteAsync(new TestCommand("throwing-projector"), TestContext.Current.CancellationToken));

        Assert.Equal("projection failed", exception.Message);
        Assert.Equal(1, harness.AppendBlock.AttemptCount);
    }

    [Fact]
    public async Task ExecuteAsync_WhenAppendThrows_ShouldPropagateException()
    {
        using var harness = new StateManagerHarness();
        var expected = new InvalidOperationException("append failed");
        var appendBlock = new TestAppendEventsBlock(harness.EventStore)
        {
            AppendException = expected
        };
        var projector = StateManagerHarness.CreateProjector();
        using var saveBlock = new SaveProjectionBlock(Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance, null, new ManualTimeProvider());
        using var stateManager = new StateManager<TestState>(
            harness.EventStore,
            appendBlock,
            projector,
            new LRUCache<ProjectionId, Task<Projection?>>(100, TimeSpan.FromMinutes(1)),
            saveBlock,
            null);
        var decider = new DelegateDeciderProxy<TestCommand, TestState>(
            decideWithoutState: _ => DecideResult.Success(CreateEvent()));
        using var handler = new CommandHandler<TestCommand, TestState>(decider, stateManager);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.ExecuteAsync(new TestCommand("throwing-append"), TestContext.Current.CancellationToken));

        Assert.Same(expected, exception);
    }

    [Fact]
    public async Task ExecuteAsync_WhenAppendIsCanceled_ShouldCancelTask()
    {
        var eventStore = new ThrowingEventStore(appendException: new OperationCanceledException());
        var appendBlock = new TestAppendEventsBlock(eventStore);
        var projector = StateManagerHarness.CreateProjector();
        using var saveBlock = new SaveProjectionBlock(Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance, null, new ManualTimeProvider());
        using var stateManager = new StateManager<TestState>(
            eventStore,
            appendBlock,
            projector,
            new LRUCache<ProjectionId, Task<Projection?>>(100, TimeSpan.FromMinutes(1)),
            saveBlock,
            null);
        var decider = new DelegateDeciderProxy<TestCommand, TestState>(
            decideWithoutState: _ => DecideResult.Success(CreateEvent()));
        using var handler = new CommandHandler<TestCommand, TestState>(decider, stateManager);

        _ = await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            handler.ExecuteAsync(new TestCommand("append-canceled"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ExecuteAsync_WithCanceledToken_ShouldCancelTask()
    {
        using var harness = new StateManagerHarness();
        var decider = new DelegateDeciderProxy<TestCommand, TestState>(
            decideWithoutState: _ => DecideResult.Success(CreateEvent()));
        using var handler = new CommandHandler<TestCommand, TestState>(decider, harness.StateManager);
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        _ = await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            handler.ExecuteAsync(new TestCommand("canceled"), cts.Token));
    }

    [Fact]
    public async Task ExecuteAsync_WithTwoHandlersSharingStateManager_IgnoresForeignResponses()
    {
        using var harness = new StateManagerHarness();
        var deciderA = new DelegateDeciderProxy<TestCommand, TestState>(
            decideWithoutState: _ => DecideResult.Success(CreateEvent()));
        var deciderB = new DelegateDeciderProxy<TestCommand, TestState>(
            decideWithoutState: _ => DecideResult.Success(CreateEvent()));
        using var handler = new CommandHandler<TestCommand, TestState>(deciderA, harness.StateManager);
        using var foreignHandler = new CommandHandler<TestCommand, TestState>(deciderB, harness.StateManager);

        var result = await handler.ExecuteAsync(new TestCommand("foreign-response"), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.State.Count);
    }

    [Fact]
    public async Task ExecuteAsync_WhenAppendIsCanceled_ProcessesLateAppendResponse()
    {
        var eventStore = new ThrowingEventStore(appendException: new OperationCanceledException());
        var appendBlock = new TestAppendEventsBlock(eventStore);
        var projector = StateManagerHarness.CreateProjector();
        using var saveBlock = new SaveProjectionBlock(Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance, null, new ManualTimeProvider());
        using var stateManager = new StateManager<TestState>(
            eventStore,
            appendBlock,
            projector,
            new LRUCache<ProjectionId, Task<Projection?>>(100, TimeSpan.FromMinutes(1)),
            saveBlock,
            null);
        var decider = new DelegateDeciderProxy<TestCommand, TestState>(
            decideWithoutState: _ => DecideResult.Success(CreateEvent()));
        using var handler = new CommandHandler<TestCommand, TestState>(decider, stateManager);

        _ = await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            handler.ExecuteAsync(new TestCommand("late-append"), TestContext.Current.CancellationToken));

        Assert.Equal(1, appendBlock.AttemptCount);
        await Task.Delay(200, TestContext.Current.CancellationToken);
    }

    [Fact]
    public void AppendedEventsHelpers_DropAndCheckCompletedState()
    {
        var handlerType = typeof(CommandHandler<TestCommand, TestState>);
        var typeArguments = new[] { typeof(TestCommand), typeof(TestState) };
        var appendedEventsType = CloseNestedType(handlerType, "AppendedEvents", typeArguments);
        var loadedStateType = CloseNestedType(handlerType, "LoadedState", typeArguments);
        var requestType = CloseNestedType(handlerType, "LoadStateRequest", typeArguments);
        var completionSource = new TaskCompletionSource<ExecuteResult<TestState>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var request = Activator.CreateInstance(
            requestType,
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic,
            binder: null,
            [
                null,
                0,
                default(ProjectionId),
                default(DcbQuery),
                null,
                default(Tags),
                completionSource,
                CancellationToken.None
            ],
            culture: null)!;
        var metadata = Activator.CreateInstance(typeof(StateMetadata))!;
        var loadedState = Activator.CreateInstance(
            loadedStateType,
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic,
            binder: null,
            [null, metadata, request],
            culture: null)!;
        var appendedEvents = Activator.CreateInstance(
            appendedEventsType,
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic,
            binder: null,
            [default(AppendResult), loadedState],
            culture: null)!;
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
        var drop = handlerType.GetMethod("Drop", flags, binder: null, [appendedEventsType], modifiers: null)
            ?? throw new InvalidOperationException("Method 'Drop' was not found.");
        var isCompleted = handlerType.GetMethod("IsCompleted", flags, binder: null, [appendedEventsType], modifiers: null)
            ?? throw new InvalidOperationException("Method 'IsCompleted' was not found.");

        drop.Invoke(null, [appendedEvents]);

        Assert.False((bool)isCompleted.Invoke(null, [appendedEvents])!);
    }

    [Fact]
    public void IsOwnedResponse_RejectsForeignRequestsAndContexts()
    {
        using var harness = new StateManagerHarness();
        var decider = new DelegateDeciderProxy<TestCommand, TestState>(
            decideWithoutState: _ => DecideResult.Success(CreateEvent()));
        using var handler = new CommandHandler<TestCommand, TestState>(decider, harness.StateManager);
        using var otherHandler = new CommandHandler<TestCommand, TestState>(decider, harness.StateManager);
        var handlerType = typeof(CommandHandler<TestCommand, TestState>);
        var typeArguments = new[] { typeof(TestCommand), typeof(TestState) };
        var loadedStateType = CloseNestedType(handlerType, "LoadedState", typeArguments);
        var requestType = CloseNestedType(handlerType, "LoadStateRequest", typeArguments);
        var completionSource = new TaskCompletionSource<ExecuteResult<TestState>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
        object CreateRequest(object? owner) => Activator.CreateInstance(
            requestType,
            flags,
            binder: null,
            [
                owner,
                0,
                default(ProjectionId),
                default(DcbQuery),
                null,
                default(Tags),
                completionSource,
                CancellationToken.None
            ],
            culture: null)!;
        var foreignRequest = (LoadStateRequest<TestState>)CreateRequest(otherHandler);
        var foreignTypedRequest = new TestLoadStateRequest(default, default);
        var metadata = Activator.CreateInstance(typeof(StateMetadata))!;
        var foreignLoadedState = Activator.CreateInstance(
            loadedStateType,
            flags,
            binder: null,
            [null, metadata, foreignRequest],
            culture: null)!;
        var loadMethod = handlerType
            .GetMethods(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            .Single(static method => method.Name == "IsOwnedResponse" && method.GetParameters()[0].ParameterType.Name.StartsWith("LoadStateResponse", StringComparison.Ordinal));
        var appendMethod = handlerType
            .GetMethods(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            .Single(static method => method.Name == "IsOwnedResponse" && method.GetParameters()[0].ParameterType == typeof(AppendEventsResponse));

        Assert.False((bool)loadMethod.Invoke(handler, [new LoadStateResponse<TestState>(null, default, foreignTypedRequest)])!);
        Assert.False((bool)loadMethod.Invoke(handler, [new LoadStateResponse<TestState>(null, default, foreignRequest)])!);
        Assert.False((bool)appendMethod.Invoke(handler, [new AppendEventsResponse(AppendResult.Empty, foreignTypedRequest)])!);
        Assert.False((bool)appendMethod.Invoke(handler, [new AppendEventsResponse(AppendResult.Empty, (IContext)foreignLoadedState)])!);
    }

    static Type CloseNestedType(Type handlerType, string name, Type[] typeArguments)
    {
        var type = handlerType.GetNestedType(name, System.Reflection.BindingFlags.NonPublic)!;
        return type.IsGenericTypeDefinition ? type.MakeGenericType(typeArguments) : type;
    }

    static DcbEvent CreateEvent() => new()
    {
        EventType = new EventType("TestEventType"),
        Payload = new TestState()
    };

    static DcbEventSequenced CreateSequencedEvent(int position) =>
        new(
            new EventPosition((ulong)position),
            new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero),
            CreateEvent());
}
