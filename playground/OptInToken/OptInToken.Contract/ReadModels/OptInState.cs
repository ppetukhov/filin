namespace OptInToken.ReadModels;

/// <summary>
/// Decision state required to validate sign-up initiation and OTP confirmation rules within a dynamic consistency boundary.
/// </summary>
public sealed record OptInState
{
    /// <summary>Gets a value indicating whether a sign-up request is pending.</summary>
    public bool IsPending { get; init; }

    /// <summary>Gets a value indicating whether the OTP code was already used.</summary>
    public bool IsUsed { get; init; }

    /// <summary>Gets the display name associated with the pending sign-up.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Gets the timestamp when the OTP expires, if configured.</summary>
    public DateTimeOffset? ExpiresAt { get; init; }
}
