namespace UniqueUsername.Deciders;

/// <summary>
/// Contains shared application constants.
/// </summary>
public static class Constants
{
    /// <summary>
    /// Gets the duration for which a username remains retained before becoming available again.
    /// </summary>
    internal static readonly TimeSpan RetentionDuration = TimeSpan.FromDays(3);
}
