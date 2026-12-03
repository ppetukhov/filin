using Filin;

using UniqueUsername.Exceptions;
using UniqueUsername.ReadModels;

using static UniqueUsername.DomainEvents;


namespace UniqueUsername.Projectors;

/// <inheritdoc cref="IProjector{UsernameState}"/>
[ProjectorId("UsernameState")]
[QueryEventTypes("AccountRegistered", "UsernameClaimed", "UsernameReleased")]
[QueryTagParameters("username")]
sealed partial class UsernameStateProjector : IProjector<UsernameState>
{
    public static UsernameState Project(DcbEventSequenced domainEvent) => domainEvent.Event.Payload switch
    {
        V1.AccountRegistered or V1.UsernameClaimed => new UsernameState { IsTaken = true },
        var data => throw UnexpectedEventTypeException(data)
    };

    public static UsernameState Project(UsernameState state, DcbEventSequenced domainEvent) => domainEvent.Event.Payload switch
    {
        V1.AccountRegistered or V1.UsernameClaimed => state with { IsTaken = true, ReleasedAt = null },
        V1.UsernameReleased => state with { IsTaken = false, ReleasedAt = domainEvent.Timestamp },
        var data => throw UnexpectedEventTypeException(data)
    };

    static UnexpectedEventTypeException UnexpectedEventTypeException(object? evt) =>
        new UnexpectedEventTypeException(evt?.GetType())
            .EnrichWithProjector(typeof(UsernameStateProjector));
}
