namespace OptInToken.ReadModels;

/// <summary>
/// Read model view representing a specific opt-in registration state.
/// </summary>
public sealed record OptInView
{
    /// <summary>Gets the target user email address.</summary>
    public EmailAddress EmailAddress { get; init; }

    /// <summary>Gets the one-time password code.</summary>
    public Otp Otp { get; init; }

    /// <summary>Gets the display name of the user.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Gets a value indicating whether the sign-up was confirmed.</summary>
    public bool IsConfirmed { get; init; }

    /// <summary>Gets the timestamp when the process was initiated.</summary>
    public DateTimeOffset InitiatedAt { get; init; }

    /// <summary>Gets the expiration timestamp of the OTP.</summary>
    public DateTimeOffset? ExpiresAt { get; init; }

    /// <summary>Gets the timestamp when the sign-up was confirmed.</summary>
    public DateTimeOffset? ConfirmedAt { get; init; }
}
