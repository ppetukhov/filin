using System.Collections.Immutable;

namespace UniqueUsername.ReadModels;

/// <summary>
/// Represents the read state required to validate a username change.
/// </summary>
public sealed record UsernameChangeState
{
    /// <summary>
    /// Gets the accounts observed in the event streams, keyed by account identifier.
    /// </summary>
    public ImmutableDictionary<AccountId, AccountState> Accounts { get; init; } = [];

    /// <summary>
    /// Gets the usernames observed in the event streams, keyed by normalized username.
    /// </summary>
    public ImmutableDictionary<Username, UsernameState> Usernames { get; init; } = [];
}
