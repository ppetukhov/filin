using Filin;

using UniqueUsername.ReadModels;

namespace UniqueUsername.UseCases;

/// <summary>
/// Represents a query to retrieve a single account by its identifier.
/// </summary>
/// <param name="AccountId">The unique identifier of the account to retrieve.</param>
public sealed partial record GetAccountById([EventTag("account")] AccountId AccountId) : IQuery<AccountView>;
