namespace UniqueUsername.ReadModels;

/// <summary>
/// Represents the read state required to validate username availability during account registration.
/// </summary>
public sealed record UsernameState
{
    /// <summary>
    /// Gets a value indicating whether the username is currently taken.
    /// </summary>
    public required bool IsTaken { get; init; }

    /// <summary>
    /// Gets the timestamp when the username was last released, or <see langword="null"/> if it has never been released.
    /// </summary>
    public DateTimeOffset? ReleasedAt { get; init; }
}
