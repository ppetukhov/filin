using Filin;

using static OptInToken.DomainEvents;

namespace OptInToken;

[Decider]
sealed class InitiateSignUpDecider : IDecider<InitiateSignUp, OptInState>
{
    public static DecideResult Decide(InitiateSignUp command) => ToEvent(command);

    public static DecideResult Decide(InitiateSignUp command, OptInState state) => ToEvent(command);

    static DecideResult ToEvent(InitiateSignUp command) =>
        new V1.SignUpInitiated(
            command.EmailAddress,
            command.Otp,
            command.Name,
            command.Now.AddMinutes(60)).ToDcbEvent(command);
}

[Decider]
sealed class ConfirmSignUpDecider : IDecider<ConfirmSignUp, OptInState>
{
    public static DecideResult Decide(ConfirmSignUp command) =>
        DomainErrors.OptIn.NotFound(command.EmailAddress, command.Otp);

    public static DecideResult Decide(ConfirmSignUp command, OptInState state)
    {
        if (!state.SignUps.TryGetValue((command.EmailAddress, command.Otp), out var signUp))
        {
            return DomainErrors.OptIn.NotFound(command.EmailAddress, command.Otp);
        }

        if (signUp.IsUsed)
        {
            return DomainErrors.OptIn.AlreadyUsed(command.EmailAddress, command.Otp);
        }

        if (signUp.ExpiresAt <= command.Now)
        {
            return DomainErrors.OptIn.Expired(command.EmailAddress, command.Otp);
        }

        return new V1.SignUpConfirmed(command.EmailAddress, command.Otp, signUp.Name)
            .ToDcbEvent(command);
    }
}
