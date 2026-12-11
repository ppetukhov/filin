using Filin;

using OptInToken.ReadModels;

namespace OptInToken.UseCases;

/// <summary>
/// Command to initiate a double opt-in sign-up process with an OTP code.
/// </summary>
/// <param name="EmailAddress">The target user email address.</param>
/// <param name="Otp">The generated one-time password code.</param>
/// <param name="Name">The display name of the user registering.</param>
/// <param name="ExpiresAt">Optional timestamp when the OTP code expires.</param>
/// <param name="InitiatedAt">Timestamp when the opt-in process was initiated.</param>
public sealed partial record InitiateSignUp(
    [EventTag("emailAddress")] EmailAddress EmailAddress,
    [EventTag("otp")] Otp Otp,
    string Name,
    DateTimeOffset? ExpiresAt,
    DateTimeOffset InitiatedAt) : ICommand<OptInState>;
