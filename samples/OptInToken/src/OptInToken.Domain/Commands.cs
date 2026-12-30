using Filin;

namespace OptInToken;

public sealed partial record InitiateSignUp(
    [EventTag("emailAddress")] string EmailAddress,
    [EventTag("otp")] string Otp,
    string Name,
    DateTimeOffset Now) : ICommand<OptInState>;

public sealed partial record ConfirmSignUp(
    [EventTag("emailAddress")] string EmailAddress,
    [EventTag("otp")] string Otp,
    DateTimeOffset Now) : ICommand<OptInState>;
