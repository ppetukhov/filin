using Filin;

using UniqueUsername.ReadModels;

namespace UniqueUsername.UseCases;

/// <summary>
/// Represents a command to register a new account.
/// </summary>
/// <param name="AccountId">The unique identifier of the account whose username changes.</param>
/// <param name="Username">The username for the new account.</param>
/// <param name="Now">The timestamp when the account registration was requested.</param>
public sealed partial record RegisterAccount(
    [EventTag("account")] AccountId AccountId,
    [EventTag("username")] Username Username,
    DateTimeOffset Now) : ICommand<UsernameState>;
