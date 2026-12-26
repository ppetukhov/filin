using Filin;

using UniqueUsername.Exceptions;
using UniqueUsername.ReadModels;

namespace UniqueUsername.Projectors;

[Projector("AccountViewProjector", InMemoryOnly = true)]
[QueryEventTypes("AccountRegistered", "AccountClosed", "UsernameClaimed", "UsernameReleased")]
[QueryTagParameters("username")]
sealed partial class AccountViewProjector : IProjector<AccountView>
{
    public static AccountView Project(DcbEventSequenced e) => e.Event.Payload switch
    {
        DomainEvents.V1.AccountRegistered evt => new AccountView
        {
            Username = evt.Username,
            IsActive = true,
            ClosedAt = null
        },
        DomainEvents.V1.UsernameClaimed evt => new AccountView
        {
            Username = evt.Username,
            IsActive = true,
            ClosedAt = null
        },
        DomainEvents.V1.AccountClosed evt => new AccountView
        {
            Username = evt.Username,
            IsActive = false,
            ClosedAt = e.Timestamp
        },
        DomainEvents.V1.UsernameReleased evt => new AccountView
        {
            Username = evt.Username,
            IsActive = false,
            ClosedAt = e.Timestamp
        },
        var evt => throw new UnexpectedEventTypeException(evt?.GetType())
    };

    public static AccountView Project(DcbEventSequenced e, AccountView s) => e.Event.Payload switch
    {
        DomainEvents.V1.AccountRegistered evt => s with { Username = evt.Username, IsActive = true, ClosedAt = null },
        DomainEvents.V1.UsernameClaimed evt => s with { Username = evt.Username, IsActive = true, ClosedAt = null },
        DomainEvents.V1.AccountClosed => s with { IsActive = false, ClosedAt = e.Timestamp },
        DomainEvents.V1.UsernameReleased => s with { IsActive = false, ClosedAt = e.Timestamp },
        var evt => throw new UnexpectedEventTypeException(evt?.GetType())
    };
}
