using Filin;

using OptInToken.ReadModels;

namespace OptInToken.UseCases;

/// <summary>
/// Query to retrieve details for a specific email address and OTP code combination.
/// </summary>
/// <param name="EmailAddress">The target user email address.</param>
/// <param name="Otp">The one-time password code.</param>
public sealed partial record GetOptIn(
    [EventTag("emailAddress")] EmailAddress EmailAddress,
    [EventTag("otp")] Otp Otp) : IQuery<OptInView>;
