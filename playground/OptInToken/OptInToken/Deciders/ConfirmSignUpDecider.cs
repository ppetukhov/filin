using Filin;

using OptInToken.ReadModels;
using OptInToken.UseCases;

using static OptInToken.DomainEvents;

namespace OptInToken.Deciders;

[Decider]
sealed class ConfirmSignUpDecider : IDecider<ConfirmSignUp, OptInState>
{
    public static DecideResult Decide(ConfirmSignUp command) =>
        DomainErrors.OptIn.NotFound(command.EmailAddress, command.Otp);

    public static DecideResult Decide(ConfirmSignUp command, OptInState state)
    {
        if (!state.IsPending)
        {
            return DomainErrors.OptIn.NotFound(command.EmailAddress, command.Otp);
        }

        if (state.IsUsed)
        {
            return DomainErrors.OptIn.AlreadyUsed(command.EmailAddress, command.Otp);
        }

        if (state.ExpiresAt.HasValue && state.ExpiresAt.Value <= command.ConfirmedAt)
        {
            return DomainErrors.OptIn.Expired(command.EmailAddress, command.Otp);
        }

        return new V1.SignUpConfirmed(command.EmailAddress, command.Otp, state.Name, command.ConfirmedAt).ToDcbEvent(command);
    }
}
