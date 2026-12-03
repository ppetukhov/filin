using System.Collections.Immutable;

namespace UniqueUsername.ReadModels;

/// <summary>
/// Represents a view model containing a collection of accounts.
/// </summary>
public sealed record AccountsView
{
    /// <summary>
    /// Gets the collection of accounts.
    /// </summary>
    public required ImmutableArray<AccountView> Accounts { get; init; }
}

/// <summary>
/// Represents a view model of an individual account.
/// </summary>
public sealed record AccountView
{
    /// <summary>
    /// Gets the unique identifier of the account.
    /// </summary>
    public required Guid Id { get; init; }

    /// <summary>
    /// Gets the username of the account.
    /// </summary>
    public string Username { get; init; } = string.Empty;

    /// <summary>
    /// Gets a value indicating whether the account is active.
    /// </summary>
    public bool IsActive { get; init; }

    /// <summary>
    /// Gets the timestamp at which the account was closed, if applicable.
    /// </summary>
    public DateTimeOffset? ClosedAt { get; init; }
}
