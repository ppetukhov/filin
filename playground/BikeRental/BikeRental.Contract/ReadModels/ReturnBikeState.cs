namespace BikeRental.ReadModels;

/// <summary>
/// Represents the decision state required to validate bike return rules.
/// </summary>
public sealed record ReturnBikeState
{
    /// <summary>
    /// Gets the current status of the target bike.
    /// </summary>
    public BikeStatus Status { get; init; } = BikeStatus.Unknown;

    /// <summary>
    /// Gets the identifier of the member who currently holds the rental, if any.
    /// </summary>
    public MemberId? CurrentMemberId { get; init; }
}
