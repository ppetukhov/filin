namespace BikeRental.ReadModels;

/// <summary>
/// Represents the decision state for bike lifecycle transitions.
/// </summary>
public sealed record BikeStatusState
{
    /// <summary>
    /// Gets the current status of the bike.
    /// </summary>
    public BikeStatus Status { get; init; } = BikeStatus.Unknown;
}
