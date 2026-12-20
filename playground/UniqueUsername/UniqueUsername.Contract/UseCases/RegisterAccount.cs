using Filin;

using UniqueUsername.ReadModels;

namespace UniqueUsername.UseCases;

/// <summary>
/// Represents a command to register a new account.
/// </summary>
/// <param name="Username">The username for the new account.</param>
/// <param name="Now">The timestamp when the account registration was requested.</param>
public sealed partial record RegisterAccount(
    [EventTag("username")] Username Username,
    DateTimeOffset Now) : ICommand<UsernameState>;
