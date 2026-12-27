using Filin.Storage.DataFlow;

namespace Filin.Internal;

abstract class LoadStateRequest<TState>(ProjectionId projectionId, DcbQuery query) : IContext
    where TState : notnull
{
    public ProjectionId ProjectionId => projectionId;

    public DcbQuery Query => query;

    public virtual Tags Tags => default;

    public virtual bool CheckChainConflicts => false;

    public abstract CancellationToken CancellationToken { get; }

    public abstract bool TrySetCanceled(CancellationToken cancellationToken);
    public abstract bool TrySetException(Exception exception);
};
