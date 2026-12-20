using Filin;

using UniqueUsername.ReadModels;

namespace UniqueUsername.UseCases;

/// <summary>
/// Represents a command to close an existing account.
/// </summary>
/// <param name="Username">The username of the account to close.</param>
public sealed partial record CloseAccount([EventTag("username")] Username Username) : ICommand<AccountState>;
