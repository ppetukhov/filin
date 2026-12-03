using Filin;

using UniqueUsername.Exceptions;
using UniqueUsername.ReadModels;

using V1 = UniqueUsername.DomainEvents.V1;

namespace UniqueUsername.Projectors;

/// <inheritdoc cref="IProjector{UsernameChangeState}"/>
[ProjectorId("UsernameChangeStateProjector")]
[QueryEventTypes(1, "AccountRegistered", "AccountClosed", "UsernameClaimed")]
[QueryTagParameters(1, "account")]
[QueryEventTypes(2, "AccountRegistered", "UsernameClaimed", "UsernameReleased")]
[QueryTagParameters(2, "username")]
sealed partial class UsernameChangeStateProjector : IProjector<UsernameChangeState>
{
    public static UsernameChangeState Project(DcbEventSequenced e) => e.Event.Payload switch
    {
        V1.AccountRegistered evt => Apply(new(), evt),
        V1.AccountClosed evt => Apply(new(), evt, e.Timestamp),
        V1.UsernameClaimed evt => Apply(new(), evt),
        V1.UsernameReleased evt => Apply(new(), evt, e.Timestamp),
        var evt => throw UnexpectedEventTypeException(evt)
    };

    public static UsernameChangeState Project(UsernameChangeState s, DcbEventSequenced e) =>
        e.Event.Payload switch
        {
            V1.AccountRegistered evt => Apply(s, evt),
            V1.AccountClosed evt => Apply(s, evt, e.Timestamp),
            V1.UsernameClaimed evt => Apply(s, evt),
            V1.UsernameReleased evt => Apply(s, evt, e.Timestamp),
            var evt => throw UnexpectedEventTypeException(evt)
        };

    static UsernameChangeState Apply(UsernameChangeState state, V1.AccountRegistered evt)
    {
        var accounts = state.Accounts.TryGetValue(evt.AccountId, out var existing)
            ? state.Accounts.SetItem(evt.AccountId, existing with { IsActive = true, Username = evt.Username })
            : state.Accounts.Add(evt.AccountId, new AccountState { IsActive = true, Username = evt.Username });

        var usernames = state.Usernames.SetItem(evt.Username, new UsernameState { IsTaken = true });

        return state with { Accounts = accounts, Usernames = usernames };
    }

    static UsernameChangeState Apply(UsernameChangeState state, V1.AccountClosed evt, DateTimeOffset ts)
    {
        if (!state.Accounts.TryGetValue(evt.AccountId, out var existing))
        {
            return state;
        }

        var usernames = state.Usernames.SetItem(existing.Username, new UsernameState { IsTaken = false, ReleasedAt = ts });

        return state with
        {
            Accounts = state.Accounts.SetItem(evt.AccountId, existing with { IsActive = false }),
            Usernames = usernames
        };
    }

    static UsernameChangeState Apply(UsernameChangeState state, V1.UsernameClaimed evt)
    {
        var usernames = state.Usernames
            .SetItem(evt.Username, new UsernameState { IsTaken = true });

        var accounts = state.Accounts.TryGetValue(evt.AccountId, out var existing)
            ? state.Accounts.SetItem(evt.AccountId, existing with { Username = evt.Username })
            : state.Accounts.Add(evt.AccountId, new AccountState { IsActive = true, Username = evt.Username });

        return state with { Accounts = accounts, Usernames = usernames };
    }

    static UsernameChangeState Apply(UsernameChangeState state, V1.UsernameReleased evt, DateTimeOffset ts) =>
        state with
        {
            Usernames = state.Usernames.SetItem(evt.Username, new UsernameState { IsTaken = false, ReleasedAt = ts })
        };

    static UnexpectedEventTypeException UnexpectedEventTypeException(object? evt) =>
        new UnexpectedEventTypeException(evt?.GetType())
            .EnrichWithProjector(typeof(UsernameChangeStateProjector));
}
