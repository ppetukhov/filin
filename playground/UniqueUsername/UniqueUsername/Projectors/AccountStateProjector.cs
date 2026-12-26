using Filin;

using UniqueUsername.Exceptions;
using UniqueUsername.ReadModels;

using static UniqueUsername.DomainEvents;

namespace UniqueUsername.Projectors;

[Projector("AccountStateProjector", InMemoryOnly = true)]
[QueryEventTypes("AccountRegistered", "AccountClosed", "UsernameClaimed", "UsernameReleased")]
[QueryTagParameters("username")]
sealed partial class AccountStateProjector : IProjector<AccountState>
{
    public static AccountState Project(DcbEventSequenced e) => e.Event.Payload switch
    {
        V1.AccountRegistered evt => new AccountState { IsActive = true, Username = evt.Username },
        V1.UsernameClaimed evt => new AccountState { IsActive = true, Username = evt.Username },
        V1.AccountClosed evt => new AccountState { IsActive = false, Username = evt.Username },
        V1.UsernameReleased evt => new AccountState { IsActive = false, Username = evt.Username },
        var evt => throw new UnexpectedEventTypeException(evt?.GetType())
    };

    public static AccountState Project(DcbEventSequenced e, AccountState state) => e.Event.Payload switch
    {
        V1.AccountRegistered evt => state with { IsActive = true, Username = evt.Username },
        V1.UsernameClaimed evt => state with { IsActive = true, Username = evt.Username },
        V1.AccountClosed evt => state with { IsActive = false, Username = evt.Username },
        V1.UsernameReleased evt => state with { IsActive = false, Username = evt.Username },
        var evt => throw new UnexpectedEventTypeException(evt?.GetType())
    };
}
