using System.Threading.Tasks.Dataflow;

using Filin.Internal;
using Filin.Storage;
using Filin.Storage.DataFlow;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Filin.Tests;

sealed class TestAppendEventsBlock : IAppendEventsBlock
{
    readonly IEventStore _eventStore;
    readonly BufferBlock<AppendEventsResponse> _output = new();
    readonly ActionBlock<AppendEventRequest> _singleInput;
    readonly ActionBlock<AppendEventsRequest> _batchInput;
    readonly Lock _lock = new();
    readonly List<AppendCondition> _conditions = [];
    readonly List<IReadOnlyList<DcbEvent>> _requests = [];
    readonly List<bool> _batchRequests = [];
    int _conflictsRemaining;
    int _attemptCount;

    public TestAppendEventsBlock(IEventStore eventStore, int conflictsBeforeSuccess = 0)
    {
        _eventStore = eventStore;
        _conflictsRemaining = conflictsBeforeSuccess;

        var options = new ExecutionDataflowBlockOptions
        {
            MaxDegreeOfParallelism = 1,
            EnsureOrdered = true
        };

        _singleInput = new ActionBlock<AppendEventRequest>(request => ExecuteAsync([request.Event], request.AppendCondition, request.Context, isBatch: false), options);
        _batchInput = new ActionBlock<AppendEventsRequest>(request => ExecuteAsync([.. request.Events], request.AppendCondition, request.Context, isBatch: true), options);
        Completion = CompleteOutputAsync();
    }

    public Exception? AppendException { get; set; }

    public int AttemptCount => Volatile.Read(ref _attemptCount);

    public IReadOnlyList<AppendCondition> Conditions
    {
        get
        {
            lock (_lock)
            {
                return [.. _conditions];
            }
        }
    }

    public IReadOnlyList<IReadOnlyList<DcbEvent>> Requests
    {
        get
        {
            lock (_lock)
            {
                return [.. _requests];
            }
        }
    }

    public IReadOnlyList<bool> BatchRequests
    {
        get
        {
            lock (_lock)
            {
                return [.. _batchRequests];
            }
        }
    }

    public Task Completion { get; }

    public void Complete()
    {
        _singleInput.Complete();
        _batchInput.Complete();
    }

    public void Fault(Exception exception)
    {
        ((IDataflowBlock)_singleInput).Fault(exception);
        ((IDataflowBlock)_batchInput).Fault(exception);
        ((IDataflowBlock)_output).Fault(exception);
    }

    public IDisposable LinkTo(ITargetBlock<AppendEventsResponse> target, DataflowLinkOptions linkOptions) =>
        _output.LinkTo(target, linkOptions);

    DataflowMessageStatus ITargetBlock<AppendEventRequest>.OfferMessage(
        DataflowMessageHeader messageHeader,
        AppendEventRequest messageValue,
        ISourceBlock<AppendEventRequest>? source,
        bool consumeToAccept) =>
        ((ITargetBlock<AppendEventRequest>)_singleInput).OfferMessage(messageHeader, messageValue, source, consumeToAccept);

    DataflowMessageStatus ITargetBlock<AppendEventsRequest>.OfferMessage(
        DataflowMessageHeader messageHeader,
        AppendEventsRequest messageValue,
        ISourceBlock<AppendEventsRequest>? source,
        bool consumeToAccept) =>
        ((ITargetBlock<AppendEventsRequest>)_batchInput).OfferMessage(messageHeader, messageValue, source, consumeToAccept);

    AppendEventsResponse ISourceBlock<AppendEventsResponse>.ConsumeMessage(
        DataflowMessageHeader messageHeader,
        ITargetBlock<AppendEventsResponse> target,
        out bool messageConsumed) =>
        ((ISourceBlock<AppendEventsResponse>)_output).ConsumeMessage(messageHeader, target, out messageConsumed);

    bool ISourceBlock<AppendEventsResponse>.ReserveMessage(
        DataflowMessageHeader messageHeader,
        ITargetBlock<AppendEventsResponse> target) =>
        ((ISourceBlock<AppendEventsResponse>)_output).ReserveMessage(messageHeader, target);

    void ISourceBlock<AppendEventsResponse>.ReleaseReservation(
        DataflowMessageHeader messageHeader,
        ITargetBlock<AppendEventsResponse> target) =>
        ((ISourceBlock<AppendEventsResponse>)_output).ReleaseReservation(messageHeader, target);

    async Task CompleteOutputAsync()
    {
        await Task.WhenAll(_singleInput.Completion, _batchInput.Completion).ConfigureAwait(false);
        _output.Complete();
    }

    async Task ExecuteAsync(DcbEvent[] events, AppendCondition appendCondition, IContext context, bool isBatch)
    {
        _ = Interlocked.Increment(ref _attemptCount);

        bool conflict;

        lock (_lock)
        {
            _conditions.Add(appendCondition);
            _requests.Add(events);
            _batchRequests.Add(isBatch);

            if (_conflictsRemaining > 0)
            {
                _conflictsRemaining--;
                conflict = true;
            }
            else
            {
                conflict = false;
            }
        }

        if (AppendException is { } exception)
        {
            _ = context.TrySetException(exception);
            return;
        }

        if (conflict)
        {
            _ = await _output.SendAsync(new AppendEventsResponse(AppendResult.Conflict, context)).ConfigureAwait(false);
            return;
        }

        try
        {
            var result = events.Length == 1 && !isBatch
                ? await _eventStore.AppendAsync(events[0], appendCondition, context.CancellationToken).ConfigureAwait(false)
                : await _eventStore.AppendAsync(events, appendCondition, context.CancellationToken).ConfigureAwait(false);

            _ = await _output.SendAsync(new AppendEventsResponse(result, context)).ConfigureAwait(false);
        }
        catch (OperationCanceledException ex)
        {
            _ = context.TrySetCanceled(ex.CancellationToken);
            _ = await _output.SendAsync(new AppendEventsResponse(AppendResult.Empty, context)).ConfigureAwait(false);
        }
#pragma warning disable CA1031 // Test helper must report all failures through the context.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            _ = context.TrySetException(ex);
            _ = await _output.SendAsync(new AppendEventsResponse(AppendResult.Empty, context)).ConfigureAwait(false);
        }
    }
}

sealed class StubProjectionStore : IProjectionStore
{
    readonly Lock _lock = new();
    readonly Dictionary<ProjectionId, Projection> _projections = [];
    readonly List<ProjectionId> _loadCalls = [];
    readonly List<Projection> _savedSingle = [];
    readonly List<Projection[]> _savedBatches = [];

    public Exception? LoadException { get; set; }

    public Exception? SaveException { get; set; }

    public int LoadCallCount
    {
        get
        {
            lock (_lock)
            {
                return _loadCalls.Count;
            }
        }
    }

    public IReadOnlyList<ProjectionId> LoadCalls
    {
        get
        {
            lock (_lock)
            {
                return [.. _loadCalls];
            }
        }
    }

    public IReadOnlyList<Projection> SavedSingle
    {
        get
        {
            lock (_lock)
            {
                return [.. _savedSingle];
            }
        }
    }

    public IReadOnlyList<Projection[]> SavedBatches
    {
        get
        {
            lock (_lock)
            {
                return [.. _savedBatches];
            }
        }
    }

    public void Seed(Projection projection)
    {
        lock (_lock)
        {
            _projections[projection.Id] = projection;
        }
    }

    public Task<Projection?> LoadAsync(ProjectionId projectionId, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            _loadCalls.Add(projectionId);
        }

        if (LoadException is { } exception)
        {
            return Task.FromException<Projection?>(exception);
        }

        lock (_lock)
        {
            _ = _projections.TryGetValue(projectionId, out var projection);
            return Task.FromResult(projection);
        }
    }

    public Task SaveAsync(Projection projection, CancellationToken cancellationToken)
    {
        if (SaveException is { } exception)
        {
            lock (_lock)
            {
                _savedSingle.Add(projection);
            }

            return Task.FromException(exception);
        }

        lock (_lock)
        {
            _savedSingle.Add(projection);
            _projections[projection.Id] = projection;
        }

        return Task.CompletedTask;
    }

    public Task SaveAsync(IEnumerable<Projection> projections, CancellationToken cancellationToken)
    {
        var items = projections.ToArray();

        if (SaveException is { } exception)
        {
            lock (_lock)
            {
                _savedBatches.Add(items);
            }

            return Task.FromException(exception);
        }

        lock (_lock)
        {
            _savedBatches.Add(items);

            foreach (var projection in items)
            {
                _projections[projection.Id] = projection;
            }
        }

        return Task.CompletedTask;
    }

    public Task ClearAsync(ProjectionId projectionId, EventPosition position, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            _ = _projections.Remove(projectionId);
        }

        return Task.CompletedTask;
    }
}

sealed class ManualTimeProvider : TimeProvider
{
    readonly Lock _lock = new();
    readonly List<ManualTimer> _timers = [];

    public override DateTimeOffset GetUtcNow() => new(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = new ManualTimer(callback, state);

        lock (_lock)
        {
            _timers.Add(timer);
        }

        return timer;
    }

    public void FireTimers()
    {
        ManualTimer[] timers;

        lock (_lock)
        {
            timers = [.. _timers];
        }

        foreach (var timer in timers)
        {
            timer.Fire();
        }
    }

    sealed class ManualTimer(TimerCallback callback, object? state) : ITimer
    {
        bool _disposed;

        public bool Change(TimeSpan dueTime, TimeSpan period) => !_disposed;

        public void Dispose()
        {
            _disposed = true;
            GC.SuppressFinalize(this);
        }

        public ValueTask DisposeAsync()
        {
            _disposed = true;
            GC.SuppressFinalize(this);
            return ValueTask.CompletedTask;
        }

        public void Fire()
        {
            if (!_disposed)
            {
                callback(state);
            }
        }
    }
}

sealed class TestLoggerFactory : ILoggerFactory
{
    readonly Lock _lock = new();
    readonly List<LogEntry> _entries = [];

    public IReadOnlyList<LogEntry> Entries
    {
        get
        {
            lock (_lock)
            {
                return [.. _entries];
            }
        }
    }

    public ILogger CreateLogger(string categoryName) => new TestLogger(this, categoryName);

    public void AddProvider(ILoggerProvider provider) { }

    public void Dispose() { }

    internal void Add(LogEntry entry)
    {
        lock (_lock)
        {
            _entries.Add(entry);
        }
    }

    sealed class TestLogger(TestLoggerFactory factory, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter) =>
            factory.Add(new LogEntry(logLevel, eventId, formatter(state, exception), exception, category));
    }
}

sealed record LogEntry(LogLevel Level, EventId EventId, string Message, Exception? Exception, string Category);

sealed class ThrowingEventStore(Exception? readException = null, Exception? appendException = null) : IEventStore
{
    public Task<AppendResult> AppendAsync(DcbEvent dcbEvent, AppendCondition appendCondition, CancellationToken cancellationToken)
    {
        if (appendException is not null)
        {
            return Task.FromException<AppendResult>(appendException);
        }

        throw new NotSupportedException();
    }

    public Task<AppendResult> AppendAsync(IEnumerable<DcbEvent> dcbEvents, AppendCondition appendCondition, CancellationToken cancellationToken)
    {
        if (appendException is not null)
        {
            return Task.FromException<AppendResult>(appendException);
        }

        throw new NotSupportedException();
    }

    public IAsyncEnumerable<DcbEventSequenced> ReadAsync(DcbQuery query, EventPosition after) => ReadCore();

    public Task<ReadResult> ReadWithCheckpointAsync(DcbQuery query, EventPosition after, CancellationToken cancellationToken)
    {
        if (readException is not null)
        {
            return Task.FromException<ReadResult>(readException);
        }

        return Task.FromResult(new ReadResult(Array.Empty<DcbEventSequenced>(), default));
    }

    public IAsyncEnumerable<DcbEventSequenced> Subscribe(DcbQuery query, EventPosition after) => ReadCore();

    async IAsyncEnumerable<DcbEventSequenced> ReadCore()
    {
        await Task.CompletedTask;

        if (readException is not null)
        {
            throw readException;
        }

        yield break;
    }
}

sealed class StateManagerHarness : IDisposable
{
    public StateManagerHarness(
        IEventStore? eventStore = null,
        StubProjectionStore? projectionStore = null,
        LRUCache<ProjectionId, Task<Projection?>>? cache = null,
        DelegateProjectorProxy<TestState>? projector = null,
        ManualTimeProvider? timeProvider = null)
    {
        EventStore = eventStore ?? new StubEventStore();
        ProjectionStore = projectionStore;
        Cache = cache ?? new LRUCache<ProjectionId, Task<Projection?>>(100, TimeSpan.FromMinutes(1));
        TimeProvider = timeProvider ?? new ManualTimeProvider();
        Projector = projector ?? CreateProjector();
        AppendBlock = new TestAppendEventsBlock(EventStore);
        SaveProjectionBlock = new SaveProjectionBlock(NullLoggerFactory.Instance, ProjectionStore, TimeProvider);
        StateManager = new StateManager<TestState>(EventStore, AppendBlock, Projector, Cache, SaveProjectionBlock, ProjectionStore);
    }

    public IEventStore EventStore { get; }

    public StubProjectionStore? ProjectionStore { get; }

    public LRUCache<ProjectionId, Task<Projection?>> Cache { get; }

    public DelegateProjectorProxy<TestState> Projector { get; }

    public ManualTimeProvider TimeProvider { get; }

    public TestAppendEventsBlock AppendBlock { get; }

    public SaveProjectionBlock SaveProjectionBlock { get; }

    public StateManager<TestState> StateManager { get; }

    public static DelegateProjectorProxy<TestState> CreateProjector(
        ProjectionId? projectionId = null,
        Func<DcbEventSequenced, TestState>? projectInitial = null,
        Func<TestState, DcbEventSequenced, TestState>? projectNext = null,
        bool inMemoryOnly = false) =>
        new(
            projectionId ?? new ProjectionId(new ProjectorId("TestProjector"), new IdSpan("default")),
            projectInitial: projectInitial ?? (_ => new TestState(1)),
            projectNext: projectNext ?? ((state, _) => state with { Count = state.Count + 1 }),
            inMemoryOnly: inMemoryOnly);

    public void Dispose()
    {
        StateManager.Dispose();
        SaveProjectionBlock.Dispose();
    }
}

static class TestWait
{
    public static async Task UntilAsync(Func<bool> condition, int timeoutMilliseconds = 3000)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMilliseconds);

        while (!condition())
        {
            if (DateTime.UtcNow >= deadline)
            {
                Assert.Fail($"Condition was not met within {timeoutMilliseconds} ms.");
            }

            await Task.Delay(10, TestContext.Current.CancellationToken);
        }
    }

    public static async Task<Projection> ForCacheAsync(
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
}
