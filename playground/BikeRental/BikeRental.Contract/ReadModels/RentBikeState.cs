namespace BikeRental.ReadModels;

/// <summary>
/// Represents the decision state required to validate bike rental rules.
/// </summary>
public sealed record RentBikeState
{
    /// <summary>
    /// Gets the unique identifier of the target bike being evaluated.
    /// </summary>
    public BikeId? TargetBikeId { get; init; }

    /// <summary>
    /// Gets the current status of the target bike.
    /// </summary>
    public BikeStatus Status { get; init; } = BikeStatus.Unknown;

    /// <summary>
    /// Gets the count of active rentals for the target member.
    /// </summary>
    public int ActiveRentalsCount { get; init; }
}
