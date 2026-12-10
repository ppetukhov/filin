using Filin;

namespace UniqueUsername;

/// <summary>
/// Centralized factory for all domain and business errors.
/// </summary>
public static class DomainErrors
{
    internal static class Account
    {
        internal static DecideResult NotFound(Guid accountId) =>
            ("ACCOUNT_NOT_FOUND", $"Account with ID '{accountId}' was not found.");

        internal static DecideResult Closed(Guid accountId) =>
            ("ACCOUNT_CLOSED", $"Account with ID '{accountId}' was closed.");
    }

    internal static class Username
    {
        internal static DecideResult AlreadyTaken(string username) =>
            ("USERNAME_TAKEN", $"Username '{username}' is already taken.");

        internal static DecideResult AlreadyTakenWithRetention(string username, DateTimeOffset until) =>
            ("USERNAME_TAKEN", $"Username '{username}' is already taken (retention until {until}).");
    }
}
