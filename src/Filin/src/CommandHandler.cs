using System.Diagnostics;
using System.Threading.Tasks.Dataflow;

using Filin.Internal;
using Filin.Storage;
using Filin.Storage.DataFlow;

namespace Filin;

sealed class CommandHandler<TCommand, TState> : IDisposable
    where TState : notnull
    where TCommand : notnull, ICommand<TState>
{
    const int MAX_CONFLICTS_COUNT = 10;
    readonly IDeciderProxy<TCommand, TState> _decider;
    readonly StateManager<TState> _stateManager;
    readonly List<IDisposable> _disposables;
    bool _disposed;

    public CommandHandler(IDeciderProxy<TCommand, TState> decider, StateManager<TState> stateManager)
    {
        _decider = decider;
        _stateManager = stateManager;

        var execOpt = new ExecutionDataflowBlockOptions { SingleProducerConstrained = true, MaxDegreeOfParallelism = Environment.ProcessorCount };
        var linkOpt = new DataflowLinkOptions { PropagateCompletion = true };

        var decideBlock = new TransformBlock<LoadedState, DecideResponse>(Decide, execOpt);

        var toAppendEventRequestBlock = new TransformBlock<DecideResponse, AppendEventRequest>(ToAppendEventRequest, execOpt);

        var toAppendEventsRequestBlock = new TransformBlock<DecideResponse, AppendEventsRequest>(ToAppendEventsRequest, execOpt);

        var toRetryLoadStateBlock = new TransformBlock<AppendedEvents, LoadStateRequest<TState>>(static request => request.LoadedState.LoadStateRequest.AddConflict(), execOpt);

        var applyEventsBlock = new TransformBlock<AppendedEvents, SaveStateRequest<TState>>(ApplyEventsToState, execOpt);

        var chainConflictRetryBlock = new ActionBlock<LoadedState>(RetryChainConflict, execOpt);

        var stateLoadedBlock = new TransformBlock<LoadStateResponse<TState>, LoadedState>(ToLoadedState, execOpt);

        var appendedEventsBlock = new TransformBlock<AppendEventsResponse, AppendedEvents>(ToAppendedEvents, execOpt);

        var toSaveState = new TransformBlock<DecideResponse, SaveStateRequest<TState>>(ToSaveStateRequest, execOpt);

        _disposables =
        [
            toRetryLoadStateBlock.LinkTo(stateManager.LoadStateBlock),

            stateManager.LoadStateBlock.LinkTo(stateLoadedBlock, linkOpt, IsOwnedResponse),

            stateLoadedBlock.LinkTo(new ActionBlock<LoadedState>(Drop), linkOpt, IsCompleted),  // drop completed
            stateLoadedBlock.LinkTo(chainConflictRetryBlock, linkOpt, IsChainConflict),
            stateLoadedBlock.LinkTo(decideBlock, linkOpt),

            decideBlock.LinkTo(toAppendEventRequestBlock, linkOpt, static resp => resp.DecideResult.Count == 1),
            decideBlock.LinkTo(toAppendEventsRequestBlock, linkOpt, static resp => resp.DecideResult.IsSuccess),
            decideBlock.LinkTo(toSaveState, linkOpt, IsCreatedStatus), // business error but state was created
            decideBlock.LinkTo(new ActionBlock<DecideResponse>(Drop, execOpt), linkOpt, IsCompleted), // drop completed

            toAppendEventRequestBlock.LinkTo(stateManager.AppendEventsBlock, linkOpt),
            toAppendEventsRequestBlock.LinkTo(stateManager.AppendEventsBlock, linkOpt),

            stateManager.AppendEventsBlock.LinkTo(appendedEventsBlock, linkOpt, IsOwnedResponse),

            appendedEventsBlock.LinkTo(applyEventsBlock, linkOpt, static resp => resp.Result.IsSuccess),
            appendedEventsBlock.LinkTo(toRetryLoadStateBlock, linkOpt, static resp => resp.Result.IsConflict),
            appendedEventsBlock.LinkTo(new ActionBlock<AppendedEvents>(Drop, execOpt), linkOpt, IsCompleted), // drop completed

            applyEventsBlock.LinkTo(stateManager.SaveStateBlock, linkOpt),
            toSaveState.LinkTo(stateManager.SaveStateBlock, linkOpt)
        ];
    }

    public Task<ExecuteResult<TState>> ExecuteAsync(TCommand command, CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        var tags = command.GetTags();
        var query = _stateManager.Projector.GetQuery(tags);
        var projectionId = _stateManager.Projector.GetProjectionId(tags);

        var tcs = new TaskCompletionSource<ExecuteResult<TState>>();

        var request = new LoadStateRequest(this, 0, projectionId, query, command, tags, tcs, cancellationToken);

        var posted = _stateManager.LoadStateBlock.Post(request);

        if (!posted)
        {
            var ex = new MediatorException("System too busy");

            _ = tcs.TrySetException(ex);
        }

        return tcs.Task;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        foreach (var item in _disposables)
        {
            item.Dispose();
        }

        _disposables.Clear();

        _disposed = true;
    }

    static void Drop(AppendedEvents _) { }
    static void Drop(LoadedState _) { }
    static void Drop(DecideResponse _) { }

    static bool IsCompleted(LoadedState resp) => resp.LoadStateRequest.IsCompleted;
    static bool IsCompleted(DecideResponse resp) => IsCompleted(resp.LoadState);
    static bool IsCompleted(AppendedEvents resp) => IsCompleted(resp.LoadedState);
    static bool IsChainConflict(LoadedState resp) => resp.IsChainConflict;

    static AppendedEvents ToAppendedEvents(AppendEventsResponse resp) => new(resp.Result, (LoadedState)resp.Context);

    void RetryChainConflict(LoadedState loadedState)
    {
        var loadStateRequest = loadedState.LoadStateRequest;

        if (loadStateRequest.ConflictCount >= MAX_CONFLICTS_COUNT - 1)
        {
            _ = loadStateRequest.TrySetException(new MediatorException("Too many conflicts"));

            return;
        }

        var retry = loadStateRequest.AddConflict();

        if (!_stateManager.LoadStateBlock.Post(retry))
        {
            _ = retry.TrySetException(new MediatorException("System too busy"));
        }
    }

    static AppendCondition CreateAppendCondition(LoadedState loadedState)
    {
        var (_, metadata, loadStateRequest) = loadedState;

        return loadedState.AccumulatedQuery is { } accumulatedQuery
            ? new AppendCondition(accumulatedQuery, loadedState.HighWatermark ?? metadata.Position)
            : new AppendCondition(loadStateRequest.Query, metadata.Position);
    }

    static AppendEventRequest ToAppendEventRequest(DecideResponse request)
    {
        var (decideResult, loadedState) = request;

        var appendCondition = CreateAppendCondition(loadedState);

        var @event = decideResult[0];

        return new AppendEventRequest(@event, appendCondition, loadedState);
    }

    static AppendEventsRequest ToAppendEventsRequest(DecideResponse request)
    {
        var (decideResult, loadedState) = request;

        var appendCondition = CreateAppendCondition(loadedState);

        var events = new DcbEvent[decideResult.Count];

        var idx = 0;

        foreach (var evt in decideResult)
        {
            events[idx++] = evt;
        }

        return new AppendEventsRequest(events, appendCondition, loadedState);
    }

    static LoadedState ToLoadedState(LoadStateResponse<TState> resp)
    {
        var (state, metadata, loadRequest) = resp;
        return new LoadedState(state, metadata, (LoadStateRequest)loadRequest)
        {
            AccumulatedQuery = resp.AccumulatedQuery,
            HighWatermark = resp.HighWatermark,
            IsChainConflict = resp.IsChainConflict
        };
    }

    bool IsOwnedResponse(LoadStateResponse<TState> resp) => resp.LoadRequest is LoadStateRequest req && ReferenceEquals(this, req.Owner);
    bool IsOwnedResponse(AppendEventsResponse resp) => resp.Context is LoadedState ctx && ReferenceEquals(ctx.LoadStateRequest.Owner, this);
    bool IsCreatedStatus(DecideResponse request) => request.LoadState.Metadata.Status == StateStatus.Created && request.LoadState.State is not null;

    DecideResponse Decide(LoadedState loadedState)
    {
        var (state, _, loadStateRequest) = loadedState;

        if (loadStateRequest.ConflictCount >= MAX_CONFLICTS_COUNT)
        {
            var ex = new MediatorException($"Too many conflicts");

            _ = loadStateRequest.TrySetException(ex);

            return new DecideResponse(default, loadedState);
        }

        try
        {
            var decideResult = state is null ? _decider.Decide(loadStateRequest.Command) : _decider.Decide(loadStateRequest.Command, state);

            if (decideResult.IsFailure)
            {
                _ = loadStateRequest.TrySetResult(decideResult.Error);
            }

            return new DecideResponse(decideResult, loadedState);
        }
#pragma warning disable CA1031 // Modify 'Decide' to catch a more specific allowed exception type, or rethrow the exception
        catch (Exception ex)
#pragma warning restore CA1031 // Modify 'Decide' to catch a more specific allowed exception type, or rethrow the exception
        {
            _ = loadStateRequest.TrySetException(ex);

            return new DecideResponse(default, loadedState);
        }
    }

    SaveStateRequest<TState> ApplyEventsToState(AppendedEvents request)
    {
        var (appendResult, (state, metadata, loadStateRequest)) = request;

        Debug.Assert(appendResult.IsSuccess);

        try
        {
            foreach (var evt in appendResult)
            {
                var @event = evt;

                _stateManager.ApplyEvent(ref state, ref metadata, ref @event);
            }

            Debug.Assert(state is not null);

            _ = loadStateRequest.TrySetResult(state);

            return new(state, loadStateRequest.ProjectionId, metadata);
        }
#pragma warning disable CA1031 // Modify 'ApplyEventsToState' to catch a more specific allowed exception type, or rethrow the exception
        catch (Exception ex)
#pragma warning restore CA1031 // Modify 'ApplyEventsToState' to catch a more specific allowed exception type, or rethrow the exception
        {
            _ = loadStateRequest.TrySetException(ex);

            return new(default!, default, default);
        }
    }

    SaveStateRequest<TState> ToSaveStateRequest(DecideResponse request)
    {
        var (state, metadata, loadStateRequest) = request.LoadState;

        return new(state!, loadStateRequest.ProjectionId, metadata);
    }

    readonly record struct AppendedEvents(AppendResult Result, LoadedState LoadedState);
    readonly record struct DecideResponse(DecideResult DecideResult, LoadedState LoadState);
    sealed class LoadedState(TState? state, StateMetadata metadata, LoadStateRequest loadStateRequest) : IContext
    {
        public TState? State => state;
        public StateMetadata Metadata => metadata;
        public LoadStateRequest LoadStateRequest => loadStateRequest;
        public CancellationToken CancellationToken => loadStateRequest.CancellationToken;
        public DcbQuery? AccumulatedQuery { get; init; }
        public EventPosition? HighWatermark { get; init; }
        public bool IsChainConflict { get; init; }

        public bool TrySetCanceled(CancellationToken cancellationToken) => loadStateRequest.TrySetCanceled(cancellationToken);
        public bool TrySetException(Exception exception) => loadStateRequest.TrySetException(exception);
        internal void Deconstruct(out TState? state, out StateMetadata metadata, out LoadStateRequest loadStateRequest)
        {
            state = State;
            metadata = Metadata;
            loadStateRequest = LoadStateRequest;
        }
    }

    sealed class LoadStateRequest(
        CommandHandler<TCommand, TState> owner,
        int conflictCount,
        ProjectionId projectionId,
        DcbQuery query,
        TCommand command,
        Tags tags,
        TaskCompletionSource<ExecuteResult<TState>> tcs,
        CancellationToken cancellationToken) : LoadStateRequest<TState>(projectionId, query)
    {
        public CommandHandler<TCommand, TState> Owner => owner;
        public int ConflictCount => conflictCount;
        public TCommand Command => command;
        public bool IsCompleted => tcs.Task.IsCompleted;
        public override CancellationToken CancellationToken => cancellationToken;
        public override Tags Tags => tags;
        public override bool CheckChainConflicts => true;
        public LoadStateRequest AddConflict() => new(owner, conflictCount + 1, ProjectionId, Query, command, tags, tcs, CancellationToken);
        public bool TrySetResult(ExecuteResult<TState> result) => tcs.TrySetResult(result);
        public override bool TrySetCanceled(CancellationToken cancellationToken) => tcs.TrySetCanceled(cancellationToken);
        public override bool TrySetException(Exception exception) => tcs.TrySetException(exception);
    }
}
