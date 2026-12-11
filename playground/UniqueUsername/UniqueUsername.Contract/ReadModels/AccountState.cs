namespace UniqueUsername.ReadModels;

/// <summary>
/// Represents the decision state used to validate whether an account exists.
/// </summary>
public sealed record AccountState
{
    /// <summary>
    /// Gets a value indicating whether the account is active.
    /// </summary>
    public required bool IsActive { get; init; }

    /// <summary>
    /// Gets the username of the account.
    /// </summary>
    public required Username Username { get; init; }
}
