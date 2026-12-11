using Filin;

namespace OptInToken;

static partial class DomainEvents
{
    /// <summary>
    /// Version 1 domain event definitions.
    /// </summary>
    internal static partial class V1
    {
        /// <summary>
        /// Domain event emitted when a double opt-in registration is initiated with an OTP code.
        /// </summary>
        /// <param name="EmailAddress">The target user email address.</param>
        /// <param name="Otp">The generated one-time password code.</param>
        /// <param name="Name">The display name of the user registering.</param>
        /// <param name="ExpiresAt">Optional timestamp when the OTP expires.</param>
        /// <param name="InitiatedAt">Timestamp when the opt-in process was initiated.</param>
        [EventType("SignUpInitiated")]
        public sealed record SignUpInitiated(
            [EventTag("emailAddress")] EmailAddress EmailAddress,
            [EventTag("otp")] Otp Otp,
            string Name,
            DateTimeOffset? ExpiresAt,
            DateTimeOffset InitiatedAt);

        /// <summary>
        /// Domain event emitted when a user successfully confirms their sign-up using the valid OTP code.
        /// </summary>
        /// <param name="EmailAddress">The verified user email address.</param>
        /// <param name="Otp">The confirmed one-time password code.</param>
        /// <param name="Name">The display name of the user.</param>
        /// <param name="ConfirmedAt">Timestamp when the confirmation occurred.</param>
        [EventType("SignUpConfirmed")]
        public sealed record SignUpConfirmed(
            [EventTag("emailAddress")] EmailAddress EmailAddress,
            [EventTag("otp")] Otp Otp,
            string Name,
            DateTimeOffset ConfirmedAt);
    }
}
