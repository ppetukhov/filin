using Filin;

using UniqueUsername.ReadModels;

namespace UniqueUsername.UseCases;

/// <summary>
/// Represents a query to retrieve all accounts.
/// </summary>
public sealed partial record GetAllAccounts : IQuery<AccountsView>
{
    /// <inheritdoc/>
    public Tags GetTags() => [];
}
