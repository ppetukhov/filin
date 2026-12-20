using Filin;

using UniqueUsername.ReadModels;

namespace UniqueUsername.UseCases;

/// <summary>
/// Represents a command to change an account's username.
/// </summary>
/// <param name="CurrentUsername">The current username of the account whose username changes.</param>
/// <param name="NewUsername">The new username to assign to the account.</param>
/// <param name="Now">The timestamp when the username change was requested.</param>
public sealed partial record ChangeUsername(
    [EventTag("username")] Username CurrentUsername,
    [EventTag("new-username")] Username NewUsername,
    DateTimeOffset Now) : ICommand<UsernameChangeState>;
