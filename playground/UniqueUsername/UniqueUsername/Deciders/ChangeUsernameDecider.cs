using Filin;

using UniqueUsername.ReadModels;
using UniqueUsername.UseCases;

using static UniqueUsername.DomainEvents;

namespace UniqueUsername.Deciders;

/// <inheritdoc cref="IDecider{ChangeUsername, UsernameChangeState}"/>
[Decider]
sealed class ChangeUsernameDecider : IDecider<ChangeUsername, UsernameChangeState>
{
    /// <inheritdoc/>
    public static DecideResult Decide(ChangeUsername command) => DomainErrors.Account.NotFound(command.AccountId);

    /// <inheritdoc/>
    public static DecideResult Decide(ChangeUsername command, UsernameChangeState state)
    {
        if (!state.Accounts.TryGetValue(command.AccountId, out var account))
        {
            return DomainErrors.Account.NotFound(command.AccountId);
        }

        if (!account.IsActive)
        {
            return DomainErrors.Account.Closed(command.AccountId);
        }

        if (state.Usernames.TryGetValue(command.NewUsername, out var target))
        {
            if (target.IsTaken)
            {
                return DomainErrors.Username.AlreadyTaken(command.NewUsername);
            }

            if (target.ReleasedAt is { } releasedAt)
            {
                var retainedUntil = releasedAt.Add(Constants.RetentionDuration);

                if (retainedUntil >= command.Now)
                {
                    return DomainErrors.Username.AlreadyTakenWithRetention(
                        command.NewUsername, retainedUntil);
                }
            }
        }

        return
            (
                new V1.UsernameReleased(command.AccountId, account.Username).ToDcbEvent(command),
                new V1.UsernameClaimed(command.AccountId, command.NewUsername).ToDcbEvent(command)
            );
    }
}
