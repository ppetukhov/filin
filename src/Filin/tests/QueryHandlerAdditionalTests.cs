using Filin.Internal;
using Filin.Storage;

namespace Filin.Tests;

public class QueryHandlerAdditionalTests
{
    [Fact]
    public async Task QueryAsync_WhenStateLoadedFromEvents_ShouldReturnStateAndPersistProjection()
    {
        var eventStore = new StubEventStore(
        [
            CreateTestEvent(1, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero)),
            CreateTestEvent(2, new DateTimeOffset(2026, 1, 2, 3, 4, 6, TimeSpan.Zero))
        ]);
        var projectionStore = new StubProjectionStore();
        using var harness = new StateManagerHarness(eventStore, projectionStore);
        using var handler = new QueryHandler<TestQuery, TestState>(harness.StateManager);

        var state = await handler.QueryAsync(new TestQuery("course-1"), TestContext.Current.CancellationToken);

        Assert.NotNull(state);
        Assert.Equal(2, state.Count);
        var cached = await WaitForCacheAsync(harness.Cache, harness.Projector.ProjectionId);
        Assert.Equal(2, Assert.IsType<TestState>(cached.Payload).Count);
        harness.TimeProvider.FireTimers();
        await TestWait.UntilAsync(() => projectionStore.SavedSingle.Count == 1);
        Assert.Equal(new EventPosition(2), Assert.Single(projectionStore.SavedSingle).Position);
    }

    [Fact]
    public async Task QueryAsync_WhenInMemoryOnly_ShouldLoadFromEventsAndCacheWithoutStoreCalls()
    {
        var eventStore = new StubEventStore(
        [
            CreateTestEvent(1, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero)),
            CreateTestEvent(2, new DateTimeOffset(2026, 1, 2, 3, 4, 6, TimeSpan.Zero))
        ]);
        var projectionStore = new StubProjectionStore();
        var projector = StateManagerHarness.CreateProjector(inMemoryOnly: true);
        projectionStore.Seed(new Projection
        {
            Id = projector.ProjectionId,
            Position = new EventPosition(100),
            Timestamp = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
            Payload = new TestState(50)
        });
        using var harness = new StateManagerHarness(eventStore, projectionStore, projector: projector);
        using var handler = new QueryHandler<TestQuery, TestState>(harness.StateManager);

        var state = await handler.QueryAsync(new TestQuery("in-memory"), TestContext.Current.CancellationToken);

        Assert.NotNull(state);
        Assert.Equal(2, state.Count);
        var cached = await WaitForCacheAsync(harness.Cache, projector.ProjectionId);
        Assert.Equal(2, Assert.IsType<TestState>(cached.Payload).Count);
        harness.TimeProvider.FireTimers();
        await Task.Delay(100, TestContext.Current.CancellationToken);
        Assert.Equal(0, projectionStore.LoadCallCount);
        Assert.Empty(projectionStore.SavedSingle);
        Assert.Empty(projectionStore.SavedBatches);
    }

    [Fact]
    public async Task QueryAsync_WhenStateIsNull_ShouldNotSaveProjection()
    {
        var projectionStore = new StubProjectionStore();
        using var harness = new StateManagerHarness(projectionStore: projectionStore);
        using var handler = new QueryHandler<TestQuery, TestState>(harness.StateManager);

        var state = await handler.QueryAsync(new TestQuery("missing"), TestContext.Current.CancellationToken);

        Assert.Null(state);
        await Task.Delay(50, TestContext.Current.CancellationToken);
        harness.TimeProvider.FireTimers();
        await Task.Delay(50, TestContext.Current.CancellationToken);
        Assert.Empty(projectionStore.SavedSingle);
        Assert.Empty(projectionStore.SavedBatches);
    }

    [Fact]
    public async Task QueryAsync_WithCanceledToken_ShouldCancelTask()
    {
        using var harness = new StateManagerHarness();
        using var handler = new QueryHandler<TestQuery, TestState>(harness.StateManager);
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        _ = await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            handler.QueryAsync(new TestQuery("canceled"), cts.Token));
    }

    [Fact]
    public async Task QueryAsync_WhenEventStoreThrows_ShouldPropagateException()
    {
        var expected = new InvalidOperationException("read failed");
        using var harness = new StateManagerHarness(new ThrowingEventStore(expected));
        using var handler = new QueryHandler<TestQuery, TestState>(harness.StateManager);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.QueryAsync(new TestQuery("failing"), TestContext.Current.CancellationToken));

        Assert.Same(expected, exception);
    }

    [Fact]
    public async Task QueryAsync_WhenCachedStateHasNewerEvents_ShouldReturnUpdatedStateAndSaveIt()
    {
        var cachedTimestamp = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var eventTimestamp = cachedTimestamp.AddHours(1);
        var eventStore = new StubEventStore([CreateTestEvent(1, cachedTimestamp), CreateTestEvent(2, eventTimestamp)]);
        var projectionStore = new StubProjectionStore();
        using var harness = new StateManagerHarness(eventStore, projectionStore);
        var projectionId = harness.Projector.ProjectionId;
        harness.Cache.Set(projectionId, Task.FromResult<Projection?>(new Projection
        {
            Id = projectionId,
            Position = new EventPosition(1),
            Timestamp = cachedTimestamp,
            Payload = new TestState(10)
        }));
        using var handler = new QueryHandler<TestQuery, TestState>(harness.StateManager);

        var state = await handler.QueryAsync(new TestQuery("cached"), TestContext.Current.CancellationToken);

        Assert.NotNull(state);
        Assert.Equal(11, state.Count);
        var cached = await WaitForCacheAsync(harness.Cache, projectionId, projection => projection.Payload is TestState { Count: 11 });
        Assert.Equal(11, Assert.IsType<TestState>(cached.Payload).Count);
        Assert.Equal(new EventPosition(2), cached.Position);
        Assert.Equal(eventTimestamp, cached.Timestamp);
    }

    static DcbEventSequenced CreateTestEvent(int position, DateTimeOffset timestamp) =>
        new(
            new EventPosition((ulong)position),
            timestamp,
            new DcbEvent
            {
                EventType = new EventType("TestEventType"),
                Payload = new TestState(position)
            });

    static async Task<Projection> WaitForCacheAsync(
        LRUCache<ProjectionId, Task<Projection?>> cache,
        ProjectionId projectionId,
        Func<Projection, bool>? predicate = null)
    {
        var deadline = DateTime.UtcNow.AddSeconds(3);

        while (DateTime.UtcNow < deadline)
        {
            var projection = await cache.GetOrUpdate(projectionId, _ => Task.FromResult<Projection?>(null), (_, old) => old);

            if (projection is not null && (predicate is null || predicate(projection)))
            {
                return projection;
            }

            await Task.Delay(10, TestContext.Current.CancellationToken);
        }

        throw new TimeoutException("Projection was not added to cache.");
    }
}
