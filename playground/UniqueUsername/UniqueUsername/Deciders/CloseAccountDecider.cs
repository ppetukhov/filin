using Filin;

using UniqueUsername.ReadModels;
using UniqueUsername.UseCases;

using static UniqueUsername.DomainEvents;

namespace UniqueUsername.Deciders;

[Decider]
sealed class CloseAccountDecider : IDecider<CloseAccount, AccountState>
{
    public static DecideResult Decide(CloseAccount command) =>
        DomainErrors.Account.NotFound(command.AccountId);

    public static DecideResult Decide(CloseAccount command, AccountState state)
    {
        return state.IsActive
            ? (
                new V1.AccountClosed(command.AccountId).ToDcbEvent(command),
                new V1.UsernameReleased(command.AccountId, state.Username).ToDcbEvent(command)
              )
            : DomainErrors.Account.Closed(command.AccountId);
    }
}
