using Filin;

using OptInToken.ReadModels;
using OptInToken.UseCases;

using static OptInToken.DomainEvents;

namespace OptInToken.Deciders;

[Decider]
sealed class InitiateSignUpDecider : IDecider<InitiateSignUp, OptInState>
{
    public static DecideResult Decide(InitiateSignUp command) =>
        new V1.SignUpInitiated(command.EmailAddress, command.Otp, command.Name, command.ExpiresAt, command.InitiatedAt).ToDcbEvent(command);

    public static DecideResult Decide(InitiateSignUp command, OptInState state)
    {
        if (state.IsPending && !state.IsUsed && (!state.ExpiresAt.HasValue || state.ExpiresAt.Value > command.InitiatedAt))
        {
            return DomainErrors.OptIn.AlreadyPending(command.EmailAddress, command.Otp);
        }

        if (state.IsUsed)
        {
            return DomainErrors.OptIn.AlreadyUsed(command.EmailAddress, command.Otp);
        }

        return new V1.SignUpInitiated(command.EmailAddress, command.Otp, command.Name, command.ExpiresAt, command.InitiatedAt).ToDcbEvent(command);
    }
}
