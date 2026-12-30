using Filin;

namespace OptInToken;

static class DomainErrors
{
    internal static class OptIn
    {
        internal static DecideResult NotFound(string emailAddress, string otp) =>
            ("NO_PENDING_SIGNUP", $"No sign-up is pending for '{emailAddress}' and code '{otp}'.");

        internal static DecideResult AlreadyUsed(string emailAddress, string otp) =>
            ("OTP_ALREADY_USED", $"Code '{otp}' for '{emailAddress}' was already used.");

        internal static DecideResult Expired(string emailAddress, string otp) =>
            ("OTP_EXPIRED", $"Code '{otp}' for '{emailAddress}' has expired.");
    }
}
