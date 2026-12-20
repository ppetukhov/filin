using System.Collections.Immutable;

using Filin;

using UniqueUsername.Exceptions;
using UniqueUsername.ReadModels;

using V1 = UniqueUsername.DomainEvents.V1;

namespace UniqueUsername.Projectors;

/// <inheritdoc cref="IProjector{AccountsView}"/>
[ProjectorId("AccountsViewProjector")]
[QueryEventTypes("AccountRegistered", "AccountClosed", "UsernameClaimed", "UsernameReleased")]
sealed partial class AccountsViewProjector : IProjector<AccountsView>
{
    /// <inheritdoc/>
    public static AccountsView Project(DcbEventSequenced domainEvent) => domainEvent.Event.Payload switch
    {
        V1.AccountRegistered evt => new AccountsView
        {
            Accounts = [new AccountView { IsActive = true, Username = evt.Username }]
        },
        V1.UsernameClaimed evt => new AccountsView
        {
            Accounts = [new AccountView { IsActive = true, Username = evt.Username }]
        },
        V1.AccountClosed evt => new AccountsView
        {
            Accounts = [new AccountView { IsActive = false, Username = evt.Username, ClosedAt = domainEvent.Timestamp }]
        },
        V1.UsernameReleased evt => new AccountsView
        {
            Accounts = [new AccountView { IsActive = false, Username = evt.Username, ClosedAt = domainEvent.Timestamp }]
        },
        var evt => throw new UnexpectedEventTypeException(evt?.GetType())
    };

    /// <inheritdoc/>
    public static AccountsView Project(DcbEventSequenced domainEvent, AccountsView state) =>
        domainEvent.Event.Payload switch
        {
            V1.AccountRegistered evt => state with
            {
                Accounts = Upsert(state.Accounts, evt.Username, a => a with
                {
                    Username = evt.Username,
                    IsActive = true,
                    ClosedAt = null
                })
            },
            V1.UsernameClaimed evt => state with
            {
                Accounts = Upsert(state.Accounts, evt.Username, a => a with
                {
                    Username = evt.Username,
                    IsActive = true,
                    ClosedAt = null
                })
            },
            V1.AccountClosed evt => state with
            {
                Accounts = Update(state.Accounts, evt.Username, a => a with { IsActive = false, ClosedAt = domainEvent.Timestamp })
            },
            V1.UsernameReleased evt => state with
            {
                Accounts = Update(state.Accounts, evt.Username, a => a with { IsActive = false, ClosedAt = domainEvent.Timestamp })
            },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };

    static ImmutableArray<AccountView> Upsert(
        ImmutableArray<AccountView> accounts,
        Username username,
        Func<AccountView, AccountView> update)
    {
        var idx = -1;

        foreach (var item in accounts)
        {
            idx++;

            if (item.Username == username)
            {
                return accounts.SetItem(idx, update(item));
            }
        }

        return accounts.Add(update(new AccountView { Username = username, IsActive = true }));
    }

    static ImmutableArray<AccountView> Update(
        ImmutableArray<AccountView> accounts,
        Username username,
        Func<AccountView, AccountView> update)
    {
        var idx = -1;

        foreach (var item in accounts)
        {
            idx++;

            if (item.Username == username)
            {
                return accounts.SetItem(idx, update(item));
            }
        }

        return accounts;
    }
}
