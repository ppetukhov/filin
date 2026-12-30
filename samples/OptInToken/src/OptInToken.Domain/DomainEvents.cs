using Filin;

namespace OptInToken;

public static partial class DomainEvents
{
    public static partial class V1
    {
        [EventType("SignUpInitiated")]
        public sealed record SignUpInitiated(
            [EventTag("emailAddress")] string EmailAddress,
            [EventTag("otp")] string Otp,
            string Name,
            DateTimeOffset ExpiresAt);

        [EventType("SignUpConfirmed")]
        public sealed record SignUpConfirmed(
            [EventTag("emailAddress")] string EmailAddress,
            [EventTag("otp")] string Otp,
            string Name);
    }
}
