using Filin.Internal;

namespace Filin.Tests;

sealed record TestState(int Count = 0)
{
    public string? Marker { get; init; }
}

sealed record TestCommand(string Key, int EventCount = 1) : ICommand<TestState>
{
    public Tags GetTags() => Tags.Create([new Tag($"test-{Key}")]);
}

sealed record TestQuery(string Key) : IQuery<TestState>
{
    public Tags GetTags() => Tags.Create([new Tag($"test-{Key}")]);
}

sealed class DelegateDeciderProxy<TCommand, TState>(
    Func<TCommand, DecideResult>? decideWithoutState = null,
    Func<TCommand, TState, DecideResult>? decideWithState = null) : IDeciderProxy<TCommand, TState>
    where TCommand : notnull, ICommand<TState>
    where TState : notnull
{
    public DecideResult Decide(TCommand command) =>
        decideWithoutState is not null
            ? decideWithoutState(command)
            : DecideResult.Failure("NOT_FOUND", "State not found.");

    public DecideResult Decide(TCommand command, TState state) =>
        decideWithState is not null
            ? decideWithState(command, state)
            : decideWithoutState is not null
                ? decideWithoutState(command)
                : DecideResult.Failure("NOT_FOUND", "State not found.");
}

sealed class TestLoadStateRequest : LoadStateRequest<TestState>
{
    readonly TaskCompletionSource<LoadStateResponse<TestState>> _response = new(TaskCreationOptions.RunContinuationsAsynchronously);
    readonly CancellationToken _cancellationToken;

    public TestLoadStateRequest(ProjectionId projectionId, DcbQuery query, CancellationToken cancellationToken = default)
        : base(projectionId, query)
    {
        _cancellationToken = cancellationToken;
    }

    public override CancellationToken CancellationToken => _cancellationToken;

    public Exception? Exception { get; private set; }

    public bool IsCanceled { get; private set; }

    public Task<LoadStateResponse<TestState>> ResponseTask => _response.Task;

    public LoadStateResponse<TestState> Response => _response.Task.GetAwaiter().GetResult();

    public void SetResponse(LoadStateResponse<TestState> response) => _ = _response.TrySetResult(response);

    public override bool TrySetCanceled(CancellationToken cancellationToken)
    {
        IsCanceled = true;
        return true;
    }

    public override bool TrySetException(Exception exception)
    {
        Exception = exception;
        return true;
    }
}

sealed class DelegateProjectorProxy<TState>(
    ProjectionId? projectionId = null,
    Func<Tags, DcbQuery>? queryFactory = null,
    Func<DcbEventSequenced, TState>? projectInitial = null,
    Func<TState, DcbEventSequenced, TState>? projectNext = null,
    bool inMemoryOnly = false) : IProjectorProxy<TState>
    where TState : notnull
{
    public ProjectorId ProjectorId { get; } = projectionId?.ProjectorId ?? new ProjectorId("TestProjector");

    public bool InMemoryOnly { get; } = inMemoryOnly;

    public ProjectionId ProjectionId { get; } = projectionId ?? new ProjectionId(new ProjectorId("TestProjector"), new IdSpan("default"));

    public Func<DcbEventSequenced, TState> ProjectInitial { get; } = projectInitial ?? throw new InvalidOperationException("Project initial is not configured.");

    public Func<TState, DcbEventSequenced, TState> ProjectNext { get; } = projectNext ?? throw new InvalidOperationException("Project next is not configured.");

    public Func<Tags, DcbQuery> QueryFactory { get; } = queryFactory ?? (_ => default);

    public DcbQuery GetQuery(Tags tags) => QueryFactory(tags);

    public ProjectionId GetProjectionId(Tags tags) => ProjectionId;

    public TState Project(DcbEventSequenced domainEvent) => ProjectInitial(domainEvent);

    public TState Project(TState state, DcbEventSequenced domainEvent) => ProjectNext(state, domainEvent);
}
