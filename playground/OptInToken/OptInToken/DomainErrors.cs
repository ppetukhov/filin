using Filin;

namespace OptInToken;

/// <summary>
/// Centralized factory for all domain and business errors.
/// </summary>
public static class DomainErrors
{
    /// <summary>
    /// Domain errors related to double opt-in verification and OTP code evaluation.
    /// </summary>
    internal static class OptIn
    {
        /// <summary>
        /// Creates a domain error indicating that no pending sign-up exists for the specified email and OTP code.
        /// </summary>
        public static DecideResult NotFound(EmailAddress emailAddress, Otp otp) =>
            ("OPT_IN_NOT_FOUND", $"No sign-up is pending for email '{emailAddress}' and code '{otp}'.");

        /// <summary>
        /// Creates a domain error indicating that the specified OTP code has already been confirmed and used.
        /// </summary>
        public static DecideResult AlreadyUsed(EmailAddress emailAddress, Otp otp) =>
            ("OTP_ALREADY_USED", $"Code '{otp}' for email '{emailAddress}' was already used.");

        /// <summary>
        /// Creates a domain error indicating that the OTP code has expired.
        /// </summary>
        public static DecideResult Expired(EmailAddress emailAddress, Otp otp) =>
            ("OTP_EXPIRED", $"Code '{otp}' for email '{emailAddress}' has expired.");

        /// <summary>
        /// Creates a domain error indicating that a sign-up is already active and pending for this email and OTP code.
        /// </summary>
        public static DecideResult AlreadyPending(EmailAddress emailAddress, Otp otp) =>
            ("SIGN_UP_ALREADY_PENDING", $"A sign-up is already active and pending for email '{emailAddress}' and code '{otp}'.");
    }
}
