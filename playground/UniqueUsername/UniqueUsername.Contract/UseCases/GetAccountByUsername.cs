using Filin;

using UniqueUsername.ReadModels;

namespace UniqueUsername.UseCases;

/// <summary>
/// Represents a query to retrieve a single account by its username.
/// </summary>
/// <param name="Username">The username of the account to retrieve.</param>
public sealed partial record GetAccountByUsername([EventTag("username")] Username Username) : IQuery<AccountView>;
