using Filin;

namespace UniqueUsername;

/// <summary>
/// Centralized factory for all domain and business errors.
/// </summary>
public static class DomainErrors
{
    internal static class Account
    {
        internal static DecideResult NotFound(UniqueUsername.Username username) =>
            ("ACCOUNT_NOT_FOUND", $"Account with username '{username}' was not found.");

        internal static DecideResult Closed(UniqueUsername.Username username) =>
            ("ACCOUNT_CLOSED", $"Account with username '{username}' was closed.");
    }

    internal static class Username
    {
        internal static DecideResult AlreadyTaken(UniqueUsername.Username username) =>
            ("USERNAME_TAKEN", $"Username '{username}' is already taken.");

        internal static DecideResult AlreadyTakenWithRetention(UniqueUsername.Username username, DateTimeOffset until) =>
            ("USERNAME_TAKEN", $"Username '{username}' is already taken (retention until {until}).");
    }
}
