using Filin;

using OptInToken.ReadModels;

namespace OptInToken.UseCases;

/// <summary>
/// Command to confirm a pending sign-up using the received OTP code.
/// </summary>
/// <param name="EmailAddress">The target user email address.</param>
/// <param name="Otp">The received one-time password code.</param>
/// <param name="ConfirmedAt">Timestamp when the sign-up was confirmed.</param>
public sealed partial record ConfirmSignUp(
    [EventTag("emailAddress")] EmailAddress EmailAddress,
    [EventTag("otp")] Otp Otp,
    DateTimeOffset ConfirmedAt) : ICommand<OptInState>;
