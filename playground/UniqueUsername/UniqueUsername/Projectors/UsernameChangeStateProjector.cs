using Filin;

using UniqueUsername.Exceptions;
using UniqueUsername.ReadModels;

using V1 = UniqueUsername.DomainEvents.V1;

namespace UniqueUsername.Projectors;

/// <inheritdoc cref="IProjector{UsernameChangeState}"/>
[Projector("UsernameChangeStateProjector", InMemoryOnly = true)]
[QueryEventTypes(1, "AccountRegistered", "AccountClosed", "UsernameClaimed", "UsernameReleased")]
[QueryTagParameters(1, "username")]
[QueryEventTypes(2, "AccountRegistered", "AccountClosed", "UsernameClaimed", "UsernameReleased")]
[QueryTagParameters(2, "username", From = "new-username")]
sealed partial class UsernameChangeStateProjector : IProjector<UsernameChangeState>
{
    public static UsernameChangeState Project(DcbEventSequenced e) => e.Event.Payload switch
    {
        V1.AccountRegistered evt => Apply(new(), evt),
        V1.AccountClosed evt => Apply(new(), evt, e.Timestamp),
        V1.UsernameClaimed evt => Apply(new(), evt),
        V1.UsernameReleased evt => Apply(new(), evt, e.Timestamp),
        var evt => throw new UnexpectedEventTypeException(evt?.GetType())
    };

    public static UsernameChangeState Project(DcbEventSequenced e, UsernameChangeState s) =>
        e.Event.Payload switch
        {
            V1.AccountRegistered evt => Apply(s, evt),
            V1.AccountClosed evt => Apply(s, evt, e.Timestamp),
            V1.UsernameClaimed evt => Apply(s, evt),
            V1.UsernameReleased evt => Apply(s, evt, e.Timestamp),
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };

    static UsernameChangeState Apply(UsernameChangeState state, V1.AccountRegistered evt) =>
        state with
        {
            Usernames = state.Usernames.SetItem(evt.Username, new UsernameState { IsTaken = true })
        };

    static UsernameChangeState Apply(UsernameChangeState state, V1.UsernameClaimed evt) =>
        state with
        {
            Usernames = state.Usernames.SetItem(evt.Username, new UsernameState { IsTaken = true })
        };

    static UsernameChangeState Apply(UsernameChangeState state, V1.AccountClosed evt, DateTimeOffset ts) =>
        state with
        {
            Usernames = state.Usernames.SetItem(evt.Username, new UsernameState { IsTaken = false, ReleasedAt = ts })
        };

    static UsernameChangeState Apply(UsernameChangeState state, V1.UsernameReleased evt, DateTimeOffset ts) =>
        state with
        {
            Usernames = state.Usernames.SetItem(evt.Username, new UsernameState { IsTaken = false, ReleasedAt = ts })
        };
}
