using Filin;

using UniqueUsername.ReadModels;
using UniqueUsername.UseCases;

using static UniqueUsername.DomainEvents;

namespace UniqueUsername.Deciders;

/// <inheritdoc cref="IDecider{RegisterAccount, UsernameState}"/>
[Decider]
sealed class RegisterAccountDecider : IDecider<RegisterAccount, UsernameState>
{
    /// <inheritdoc/>
    public static DecideResult Decide(RegisterAccount command) =>
        new V1.AccountRegistered(command.AccountId, command.Username).ToDcbEvent(command);

    /// <inheritdoc/>
    public static DecideResult Decide(RegisterAccount command, UsernameState state)
    {
        if (state.IsTaken)
        {
            return DomainErrors.Username.AlreadyTaken(command.Username);
        }

        if (state.ReleasedAt is { } releasedAt)
        {
            var until = releasedAt.Add(Constants.RetentionDuration);

            if (until >= command.Now)
            {
                return DomainErrors.Username.AlreadyTakenWithRetention(command.Username, until);
            }
        }

        return new V1.AccountRegistered(command.AccountId, command.Username).ToDcbEvent(command);
    }
}
