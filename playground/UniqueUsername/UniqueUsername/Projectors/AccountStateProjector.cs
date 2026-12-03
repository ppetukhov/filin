using Filin;

using UniqueUsername.Exceptions;
using UniqueUsername.ReadModels;

using static UniqueUsername.DomainEvents;

namespace UniqueUsername.Projectors;

[ProjectorId("AccountStateProjector")]
[QueryEventTypes("AccountRegistered", "AccountClosed", "UsernameClaimed")]
[QueryTagParameters("account")]
sealed partial class AccountStateProjector : IProjector<AccountState>
{
    public static AccountState Project(DcbEventSequenced e) => e.Event.Payload switch
    {
        V1.AccountRegistered evt => new AccountState { IsActive = true, Username = evt.Username },
        var evt => throw UnexpectedEventTypeException(evt)
    };

    public static AccountState Project(AccountState state, DcbEventSequenced e) => e.Event.Payload switch
    {
        V1.AccountClosed => state with { IsActive = false },
        V1.UsernameClaimed evt => state with { Username = evt.Username },
        var evt => throw UnexpectedEventTypeException(evt)
    };

    static UnexpectedEventTypeException UnexpectedEventTypeException(object? evt) =>
        new UnexpectedEventTypeException(evt?.GetType())
            .EnrichWithProjector(typeof(AccountStateProjector));
}
