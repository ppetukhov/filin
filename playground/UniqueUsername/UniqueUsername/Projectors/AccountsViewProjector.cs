using System.Collections.Immutable;

using Filin;

using UniqueUsername.Exceptions;
using UniqueUsername.ReadModels;

using V1 = UniqueUsername.DomainEvents.V1;

namespace UniqueUsername.Projectors;

/// <inheritdoc cref="IProjector{AccountsView}"/>
[ProjectorId("AccountsViewProjector")]
[QueryEventTypes("AccountRegistered", "AccountClosed", "UsernameClaimed")]
sealed partial class AccountsViewProjector : IProjector<AccountsView>
{
    /// <inheritdoc/>
    public static AccountsView Project(DcbEventSequenced domainEvent) => domainEvent.Event.Payload switch
    {
        V1.AccountRegistered evt => new AccountsView
        {
            Accounts = [new AccountView { Id = evt.AccountId, IsActive = true, Username = evt.Username }]
        },
        var data => throw UnexpectedEventTypeException(data)
    };

    /// <inheritdoc/>
    public static AccountsView Project(AccountsView state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.AccountRegistered evt => state with
            {
                Accounts = Upsert(state.Accounts, evt.AccountId, a => a with
                {
                    Username = evt.Username,
                    IsActive = true
                })
            },
            V1.AccountClosed evt => state with
            {
                Accounts = Update(state.Accounts, evt.AccountId, a => a with { IsActive = false, ClosedAt = domainEvent.Timestamp })
            },
            V1.UsernameClaimed evt => state with
            {
                Accounts = Update(state.Accounts, evt.AccountId, a => a with { Username = evt.Username })
            },
            var evt => throw UnexpectedEventTypeException(evt)
        };

    static ImmutableArray<AccountView> Upsert(
        ImmutableArray<AccountView> accounts,
        Guid accountId,
        Func<AccountView, AccountView> update)
    {
        var idx = -1;

        foreach (var item in accounts)
        {
            idx++;

            if (item.Id == accountId)
            {
                return accounts.SetItem(idx, update(item));
            }
        }

        return accounts.Add(update(new AccountView { Id = accountId }));
    }

    static ImmutableArray<AccountView> Update(
        ImmutableArray<AccountView> accounts,
        Guid accountId,
        Func<AccountView, AccountView> update)
    {
        var idx = -1;

        foreach (var item in accounts)
        {
            idx++;

            if (item.Id == accountId)
            {
                return accounts.SetItem(idx, update(item));
            }
        }

        return accounts;
    }

    static UnexpectedEventTypeException UnexpectedEventTypeException(object? evt) =>
        new UnexpectedEventTypeException(evt?.GetType())
            .EnrichWithProjector(typeof(AccountsViewProjector));
}
