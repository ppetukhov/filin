using Filin;

using UniqueUsername.Exceptions;
using UniqueUsername.ReadModels;

using static UniqueUsername.DomainEvents;

namespace UniqueUsername.Projectors;

/// <inheritdoc cref="IProjector{UsernameState}"/>
[Projector("UsernameState", InMemoryOnly = true)]
[QueryEventTypes("AccountRegistered", "AccountClosed", "UsernameClaimed", "UsernameReleased")]
[QueryTagParameters("username")]
sealed partial class UsernameStateProjector : IProjector<UsernameState>
{
    public static UsernameState Project(DcbEventSequenced domainEvent) => domainEvent.Event.Payload switch
    {
        V1.AccountRegistered or V1.UsernameClaimed => new UsernameState { IsTaken = true },
        V1.AccountClosed or V1.UsernameReleased => new UsernameState { IsTaken = false, ReleasedAt = domainEvent.Timestamp },
        var evt => throw new UnexpectedEventTypeException(evt?.GetType())
    };

    public static UsernameState Project(DcbEventSequenced domainEvent, UsernameState state) => domainEvent.Event.Payload switch
    {
        V1.AccountRegistered or V1.UsernameClaimed => state with { IsTaken = true, ReleasedAt = null },
        V1.AccountClosed or V1.UsernameReleased => state with { IsTaken = false, ReleasedAt = domainEvent.Timestamp },
        var evt => throw new UnexpectedEventTypeException(evt?.GetType())
    };
}
