using System.Threading.Tasks.Dataflow;

using Filin.Internal;
using Filin.Storage;

using Microsoft.Extensions.Logging.Abstractions;

namespace Filin.Tests;

public class StateManagerTests
{
    [Fact]
    public void ApplyEvent_WithNullState_ShouldProjectInitialStateAndSetCreatedStatus()
    {
        // Arrange - Instantiate StateManager dependencies
        var projector = new ProjectorProxy<SubscribeStudentToCourseProjector, StudentCourseSubscriptionState>();
        var cache = new LRUCache<ProjectionId, Task<Projection?>>(capacity: 10, ttl: TimeSpan.FromMinutes(1));
        using var saveProjectionBlock = new SaveProjectionBlock(NullLoggerFactory.Instance, projectionStore: null, timeProvider: null);

        using var stateManager = new StateManager<StudentCourseSubscriptionState>(
            eventStore: null!,
            appendEventsBlock: new StubAppendEventsBlock(),
            projector: projector,
            cache: cache,
            saveProjectionBlock: saveProjectionBlock,
            projectionStore: null
        );

        StudentCourseSubscriptionState? state = null;
        var metadata = new StateMetadata(new EventPosition(0), DateTimeOffset.MinValue, StateStatus.Unchanged);

        var courseId = Guid.NewGuid();
        var timestamp = DateTimeOffset.UtcNow;
        var domainEvent = CreateSequencedEvent(new DomainEvents.V1.CourseCreated(courseId, "C# Event Sourcing"), position: new EventPosition(10), timestamp: timestamp);

        // Act - Apply the event when initial state is null
        stateManager.ApplyEvent(ref state, ref metadata, ref domainEvent);

        // Assert - Verify state is created and metadata status is updated to Created
        Assert.NotNull(state);
        Assert.Equal(courseId, state.CourseId);
        Assert.Equal(StateStatus.Created, metadata.Status);
        Assert.Equal(new EventPosition(10), metadata.Position);
        Assert.Equal(timestamp, metadata.Timestamp);
    }

    [Fact]
    public void ApplyEvent_WithExistingState_ShouldUpdateStateAndSetUpdatedStatus()
    {
        // Arrange - Setup initial state and StateManager
        var projector = new ProjectorProxy<SubscribeStudentToCourseProjector, StudentCourseSubscriptionState>();
        var cache = new LRUCache<ProjectionId, Task<Projection?>>(capacity: 10, ttl: TimeSpan.FromMinutes(1));
        using var saveProjectionBlock = new SaveProjectionBlock(NullLoggerFactory.Instance, projectionStore: null, timeProvider: null);

        using var stateManager = new StateManager<StudentCourseSubscriptionState>(
            eventStore: null!,
            appendEventsBlock: new StubAppendEventsBlock(),
            projector: projector,
            cache: cache,
            saveProjectionBlock: saveProjectionBlock,
            projectionStore: null
        );

        var courseId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var state = new StudentCourseSubscriptionState
        {
            CourseId = courseId,
            StudentId = studentId
        };
        var metadata = new StateMetadata(new EventPosition(1), DateTimeOffset.UtcNow.AddMinutes(-5), StateStatus.Unchanged);

        var timestamp = DateTimeOffset.UtcNow;
        var domainEvent = CreateSequencedEvent(new DomainEvents.V1.StudentSubscribed(courseId, studentId), position: new EventPosition(2), timestamp: timestamp);

        // Act - Apply event to fold existing state
        stateManager.ApplyEvent(ref state, ref metadata, ref domainEvent);

        // Assert - Verify state was folded and metadata status changed to Updated
        Assert.NotNull(state);
        Assert.Contains(courseId, state.SubscribedCourseIds);
        Assert.Equal(StateStatus.Updated, metadata.Status);
        Assert.Equal(new EventPosition(2), metadata.Position);
        Assert.Equal(timestamp, metadata.Timestamp);
    }

    [Fact]
    public void Constructor_ShouldInitializePropertiesCorrectly()
    {
        // Arrange & Act - Instantiate StateManager
        var projector = new ProjectorProxy<SubscribeStudentToCourseProjector, StudentCourseSubscriptionState>();
        var cache = new LRUCache<ProjectionId, Task<Projection?>>(capacity: 10, ttl: TimeSpan.FromMinutes(1));
        using var saveProjectionBlock = new SaveProjectionBlock(NullLoggerFactory.Instance, projectionStore: null, timeProvider: null);

        using var stateManager = new StateManager<StudentCourseSubscriptionState>(
            eventStore: null!,
            appendEventsBlock: new StubAppendEventsBlock(),
            projector: projector,
            cache: cache,
            saveProjectionBlock: saveProjectionBlock,
            projectionStore: null
        );

        // Assert - Ensure state manager correctly assigns internal proxies and Dataflow blocks
        Assert.NotNull(stateManager.Projector);
        Assert.NotNull(stateManager.LoadStateBlock);
        Assert.NotNull(stateManager.SaveStateBlock);
    }

    [Fact]
    public void Dispose_ShouldBeIdempotentAndNotThrow()
    {
        // Arrange
        var projector = new ProjectorProxy<SubscribeStudentToCourseProjector, StudentCourseSubscriptionState>();
        var cache = new LRUCache<ProjectionId, Task<Projection?>>(capacity: 10, ttl: TimeSpan.FromMinutes(1));
        using var saveProjectionBlock = new SaveProjectionBlock(NullLoggerFactory.Instance, projectionStore: null, timeProvider: null);

        var stateManager = new StateManager<StudentCourseSubscriptionState>(
            eventStore: null!,
            appendEventsBlock: new StubAppendEventsBlock(),
            projector: projector,
            cache: cache,
            saveProjectionBlock: saveProjectionBlock,
            projectionStore: null
        );

        // Act & Assert - Multiple Dispose calls should execute cleanly without exceptions
        stateManager.Dispose();
        stateManager.Dispose();
    }

    [Fact]
    public async Task LoadState_WhenNoEventsAndNoProjection_ShouldReturnNullUnchangedState()
    {
        using var harness = new StateManagerHarness();
        var request = await LoadAsync(harness.StateManager, harness.Projector.ProjectionId, default, TestContext.Current.CancellationToken);

        Assert.Null(request.Response.State);
        Assert.Equal(StateStatus.Unchanged, request.Response.Metadata.Status);
        Assert.Null(request.Exception);
        Assert.False(request.IsCanceled);
    }

    [Fact]
    public async Task LoadState_WithEvents_ShouldFoldEventsAndPopulateMetadata()
    {
        var firstTimestamp = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);
        var secondTimestamp = firstTimestamp.AddSeconds(1);
        var eventStore = new StubEventStore(
        [
            CreateTestEvent(position: 1, timestamp: firstTimestamp),
            CreateTestEvent(position: 2, timestamp: secondTimestamp)
        ]);
        using var harness = new StateManagerHarness(eventStore);
        var request = await LoadAsync(harness.StateManager, harness.Projector.ProjectionId, default, TestContext.Current.CancellationToken);

        Assert.NotNull(request.Response.State);
        Assert.Equal(2, request.Response.State.Count);
        Assert.Equal(StateStatus.Created, request.Response.Metadata.Status);
        Assert.Equal(new EventPosition(2), request.Response.Metadata.Position);
        Assert.Equal(secondTimestamp, request.Response.Metadata.Timestamp);
    }

    [Fact]
    public async Task LoadState_WithCachedProjection_ShouldReadEventsAfterProjectionPosition()
    {
        var cachedTimestamp = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var newTimestamp = cachedTimestamp.AddDays(1);
        var eventStore = new StubEventStore(
        [
            CreateTestEvent(position: 1, timestamp: cachedTimestamp),
            CreateTestEvent(position: 2, timestamp: newTimestamp)
        ]);
        var projectionId = new ProjectionId(new ProjectorId("TestProjector"), new IdSpan("cached"));
        var projector = StateManagerHarness.CreateProjector(projectionId);
        using var harness = new StateManagerHarness(eventStore: eventStore, projector: projector);
        harness.Cache.Set(projectionId, Task.FromResult<Projection?>(new Projection
        {
            Id = projectionId,
            Position = new EventPosition(1),
            Timestamp = cachedTimestamp,
            Payload = new TestState(5)
        }));

        var request = await LoadAsync(harness.StateManager, projectionId, default, TestContext.Current.CancellationToken);

        Assert.NotNull(request.Response.State);
        Assert.Equal(6, request.Response.State.Count);
        Assert.Equal(StateStatus.Updated, request.Response.Metadata.Status);
        Assert.Equal(new EventPosition(2), request.Response.Metadata.Position);
        Assert.Equal(newTimestamp, request.Response.Metadata.Timestamp);
    }

    [Fact]
    public async Task LoadState_WhenCacheMisses_ShouldLoadProjectionFromStoreAndApplyNewerEvents()
    {
        var projectionId = new ProjectionId(new ProjectorId("TestProjector"), new IdSpan("stored"));
        var storedTimestamp = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var eventTimestamp = storedTimestamp.AddHours(1);
        var projectionStore = new StubProjectionStore();
        projectionStore.Seed(new Projection
        {
            Id = projectionId,
            Position = new EventPosition(10),
            Timestamp = storedTimestamp,
            Payload = new TestState(100)
        });
        var eventStore = new StubEventStore([CreateTestEvent(position: 11, timestamp: eventTimestamp)]);
        var projector = StateManagerHarness.CreateProjector(projectionId);
        using var harness = new StateManagerHarness(eventStore, projectionStore, projector: projector);

        var request = await LoadAsync(harness.StateManager, projectionId, default, TestContext.Current.CancellationToken);

        Assert.NotNull(request.Response.State);
        Assert.Equal(101, request.Response.State.Count);
        Assert.Equal(new EventPosition(11), request.Response.Metadata.Position);
        Assert.Equal(eventTimestamp, request.Response.Metadata.Timestamp);
        Assert.Equal([projectionId], projectionStore.LoadCalls);
    }

    [Fact]
    public async Task LoadState_WhenCacheEntryIsFaulted_ShouldReloadProjectionFromStore()
    {
        var projectionId = new ProjectionId(new ProjectorId("TestProjector"), new IdSpan("faulted"));
        var projectionStore = new StubProjectionStore();
        projectionStore.Seed(new Projection
        {
            Id = projectionId,
            Position = new EventPosition(3),
            Timestamp = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
            Payload = new TestState(20)
        });
        var projector = StateManagerHarness.CreateProjector(projectionId);
        using var harness = new StateManagerHarness(projectionStore: projectionStore, projector: projector);
        harness.Cache.Set(projectionId, Task.FromException<Projection?>(new InvalidOperationException("cache failure")));

        var request = await LoadAsync(harness.StateManager, projectionId, default, TestContext.Current.CancellationToken);

        Assert.NotNull(request.Response.State);
        Assert.Equal(20, request.Response.State.Count);
        Assert.Equal(new EventPosition(3), request.Response.Metadata.Position);
        Assert.NotEmpty(projectionStore.LoadCalls);
    }

    [Fact]
    public async Task LoadState_WhenProjectionStoreAlwaysFails_ShouldFallBackToEventsAfterRetries()
    {
        var projectionId = new ProjectionId(new ProjectorId("TestProjector"), new IdSpan("failing"));
        var projectionStore = new StubProjectionStore
        {
            LoadException = new InvalidOperationException("store failure")
        };
        var eventStore = new StubEventStore([CreateTestEvent(position: 1, timestamp: DateTimeOffset.UtcNow)]);
        var projector = StateManagerHarness.CreateProjector(projectionId);
        using var harness = new StateManagerHarness(eventStore, projectionStore, projector: projector);

        var request = await LoadAsync(harness.StateManager, projectionId, default, TestContext.Current.CancellationToken);

        Assert.NotNull(request.Response.State);
        Assert.Equal(1, request.Response.State.Count);
        Assert.Equal(3, projectionStore.LoadCallCount);
    }

    [Fact]
    public async Task LoadState_WithCanceledToken_ShouldCancelRequestWithoutLoadingState()
    {
        using var harness = new StateManagerHarness();
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var request = await LoadAsync(harness.StateManager, harness.Projector.ProjectionId, default, cts.Token);

        Assert.Null(request.Response.State);
        Assert.True(request.IsCanceled);
        Assert.Null(request.Exception);
    }

    [Fact]
    public async Task LoadState_WhenEventStoreThrows_ShouldSetExceptionOnRequest()
    {
        var projector = StateManagerHarness.CreateProjector();
        using var harness = new StateManagerHarness(projector: projector);
        using var saveBlock = new SaveProjectionBlock(NullLoggerFactory.Instance, null, new ManualTimeProvider());
        using var manager = new StateManager<TestState>(
            new ThrowingEventStore(),
            new StubAppendEventsBlock(),
            projector,
            harness.Cache,
            saveBlock,
            null);
        var request = await LoadAsync(manager, projector.ProjectionId, default, TestContext.Current.CancellationToken);

        Assert.IsType<InvalidOperationException>(request.Exception);
        Assert.Null(request.Response.State);
    }

    [Fact]
    public async Task SaveStateBlock_WhenUpdated_ShouldUpdateCacheAndSaveProjection()
    {
        var projectionStore = new StubProjectionStore();
        using var harness = new StateManagerHarness(projectionStore: projectionStore);
        var projectionId = new ProjectionId(new ProjectorId("TestProjector"), new IdSpan("updated"));
        var state = new TestState(7) { Marker = "saved" };
        var timestamp = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);
        var metadata = new StateMetadata(new EventPosition(12), timestamp, StateStatus.Updated);

        var posted = harness.StateManager.SaveStateBlock.Post(new SaveStateRequest<TestState>(state, projectionId, metadata));

        Assert.True(posted);
        var cached = await WaitForCacheAsync(harness.Cache, projectionId);
        harness.TimeProvider.FireTimers();
        await TestWait.UntilAsync(() => projectionStore.SavedSingle.Count == 1);

        var saved = Assert.Single(projectionStore.SavedSingle);
        Assert.Equal(projectionId, saved.Id);
        Assert.Equal(new EventPosition(12), saved.Position);
        Assert.Equal(timestamp, saved.Timestamp);
        Assert.Same(state, saved.Payload);
        Assert.Same(cached, saved);
    }

    [Fact]
    public async Task SaveStateBlock_WhenUnchanged_ShouldNotUpdateCacheOrSaveProjection()
    {
        var projectionStore = new StubProjectionStore();
        using var harness = new StateManagerHarness(projectionStore: projectionStore);
        var projectionId = new ProjectionId(new ProjectorId("TestProjector"), new IdSpan("unchanged"));
        var metadata = new StateMetadata(new EventPosition(12), DateTimeOffset.UtcNow, StateStatus.Unchanged);

        var posted = harness.StateManager.SaveStateBlock.Post(new SaveStateRequest<TestState>(new TestState(3), projectionId, metadata));
        Assert.True(posted);

        await Task.Delay(100, TestContext.Current.CancellationToken);
        harness.TimeProvider.FireTimers();
        await Task.Delay(50, TestContext.Current.CancellationToken);

        var cached = await harness.Cache.GetOrUpdate(projectionId, _ => Task.FromResult<Projection?>(null), (_, old) => old);
        Assert.Null(cached);
        Assert.Empty(projectionStore.SavedSingle);
    }

    [Fact]
    public async Task LoadState_WhenInMemoryOnly_ShouldIgnoreStoredProjectionAndNotCallProjectionStore()
    {
        var projectionId = new ProjectionId(new ProjectorId("TestProjector"), new IdSpan("in-memory"));
        var storedTimestamp = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var eventTimestamp = storedTimestamp.AddHours(1);
        var projectionStore = new StubProjectionStore();
        projectionStore.Seed(new Projection
        {
            Id = projectionId,
            Position = new EventPosition(10),
            Timestamp = storedTimestamp,
            Payload = new TestState(100)
        });
        var eventStore = new StubEventStore([CreateTestEvent(position: 1, timestamp: eventTimestamp)]);
        var projector = StateManagerHarness.CreateProjector(projectionId, inMemoryOnly: true);
        using var harness = new StateManagerHarness(eventStore, projectionStore, projector: projector);

        var request = await LoadAsync(harness.StateManager, projectionId, default, TestContext.Current.CancellationToken);

        Assert.NotNull(request.Response.State);
        Assert.Equal(1, request.Response.State.Count);
        Assert.Equal(new EventPosition(1), request.Response.Metadata.Position);
        Assert.Equal(eventTimestamp, request.Response.Metadata.Timestamp);
        Assert.Equal(0, projectionStore.LoadCallCount);
    }

    [Fact]
    public async Task SaveStateBlock_WhenInMemoryOnly_ShouldUpdateCacheAndNotSaveProjection()
    {
        var projectionStore = new StubProjectionStore();
        var projector = StateManagerHarness.CreateProjector(inMemoryOnly: true);
        using var harness = new StateManagerHarness(projectionStore: projectionStore, projector: projector);
        var projectionId = new ProjectionId(new ProjectorId("TestProjector"), new IdSpan("in-memory-updated"));
        var state = new TestState(7) { Marker = "cached" };
        var timestamp = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);
        var metadata = new StateMetadata(new EventPosition(12), timestamp, StateStatus.Updated);

        var posted = harness.StateManager.SaveStateBlock.Post(new SaveStateRequest<TestState>(state, projectionId, metadata));

        Assert.True(posted);
        var cached = await WaitForCacheAsync(harness.Cache, projectionId);
        harness.TimeProvider.FireTimers();
        await Task.Delay(100, TestContext.Current.CancellationToken);

        Assert.Equal(projectionId, cached.Id);
        Assert.Equal(new EventPosition(12), cached.Position);
        Assert.Equal(timestamp, cached.Timestamp);
        Assert.Same(state, cached.Payload);
        Assert.Empty(projectionStore.SavedSingle);
        Assert.Empty(projectionStore.SavedBatches);
    }

    // Helper method to create sequenced DCB events
    static DcbEventSequenced CreateSequencedEvent(object payload, EventPosition position, DateTimeOffset timestamp) =>
        new(
            Position: position,
            Timestamp: timestamp,
            Event: new DcbEvent { Payload = payload, Tags = default, EventType = "StudentSubscribed" }
        );

    static DcbEventSequenced CreateTestEvent(int position, DateTimeOffset timestamp) =>
        new(
            Position: new EventPosition((ulong)position),
            Timestamp: timestamp,
            Event: new DcbEvent
            {
                EventType = new EventType("TestEventType"),
                Payload = new TestState(position)
            });

    static async Task<TestLoadStateRequest> LoadAsync(
        StateManager<TestState> stateManager,
        ProjectionId projectionId,
        DcbQuery query,
        CancellationToken cancellationToken)
    {
        var request = new TestLoadStateRequest(projectionId, query, cancellationToken);
        using var link = stateManager.LoadStateBlock.LinkTo(new ActionBlock<LoadStateResponse<TestState>>(request.SetResponse));
        Assert.True(stateManager.LoadStateBlock.Post(request));

        _ = await request.ResponseTask.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        return request;
    }

    static async Task<Projection> WaitForCacheAsync(
        LRUCache<ProjectionId, Task<Projection?>> cache,
        ProjectionId projectionId)
    {
        var deadline = DateTime.UtcNow.AddSeconds(3);

        while (DateTime.UtcNow < deadline)
        {
            var projection = await cache.GetOrUpdate(projectionId, _ => Task.FromResult<Projection?>(null), (_, old) => old);

            if (projection is not null)
            {
                return projection;
            }

            await Task.Delay(10, TestContext.Current.CancellationToken);
        }

        throw new TimeoutException("Projection was not added to cache.");
    }

    sealed class ThrowingEventStore : IEventStore
    {
        public Task<AppendResult> AppendAsync(DcbEvent dcbEvent, AppendCondition appendCondition, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<AppendResult> AppendAsync(IEnumerable<DcbEvent> dcbEvents, AppendCondition appendCondition, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public IAsyncEnumerable<DcbEventSequenced> Subscribe(DcbQuery query, EventPosition after) =>
            throw new NotSupportedException();

        public IAsyncEnumerable<DcbEventSequenced> ReadAsync(DcbQuery query, EventPosition after) => ReadCore();

        public Task<ReadResult> ReadWithCheckpointAsync(DcbQuery query, EventPosition after, CancellationToken cancellationToken) =>
            Task.FromException<ReadResult>(new InvalidOperationException("read failed"));

        static async IAsyncEnumerable<DcbEventSequenced> ReadCore()
        {
            await Task.CompletedTask;

            if (Environment.TickCount64 >= long.MinValue)
            {
                throw new InvalidOperationException("read failed");
            }

            yield return default;
        }
    }
}
