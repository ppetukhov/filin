using Filin;

using UniqueUsername.Exceptions;
using UniqueUsername.ReadModels;

namespace UniqueUsername.Projectors;

[ProjectorId("AccountViewProjector")]
[QueryEventTypes("AccountRegistered", "AccountClosed", "UsernameClaimed")]
[QueryTagParameters("account")]
sealed partial class AccountViewProjector : IProjector<AccountView>
{
    public static AccountView Project(DcbEventSequenced e) => e.Event.Payload switch
    {
        DomainEvents.V1.AccountRegistered evt => new AccountView
        {
            Id = evt.AccountId,
            Username = evt.Username,
            IsActive = true
        },
        var evt => throw new UnexpectedEventTypeException(evt?.GetType())
    };

    public static AccountView Project(DcbEventSequenced e, AccountView s) => e.Event.Payload switch
    {
        DomainEvents.V1.AccountRegistered evt => s with { Username = evt.Username, IsActive = true },
        DomainEvents.V1.AccountClosed => s with { IsActive = false, ClosedAt = e.Timestamp },
        DomainEvents.V1.UsernameClaimed evt => s with { Username = evt.Username },
        var evt => throw new UnexpectedEventTypeException(evt?.GetType())
    };
}
