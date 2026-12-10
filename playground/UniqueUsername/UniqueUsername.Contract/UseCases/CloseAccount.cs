using Filin;

using UniqueUsername.ReadModels;

namespace UniqueUsername.UseCases;

/// <summary>
/// Represents a command to close an existing account.
/// </summary>
/// <param name="AccountId">The unique identifier of the account to close.</param>
public sealed partial record CloseAccount([EventTag("account")] AccountId AccountId) : ICommand<AccountState>;
