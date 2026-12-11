namespace BikeRental.ReadModels;

/// <summary>
/// Read model representing an individual bike.
/// </summary>
public sealed record BikeView
{
    /// <summary>
    /// Gets the unique identifier of the bike.
    /// </summary>
    public BikeId Id { get; init; }

    /// <summary>
    /// Gets the current status of the bike.
    /// </summary>
    public BikeStatus Status { get; init; }

    /// <summary>
    /// Gets the member currently renting the bike, if any.
    /// </summary>
    public MemberId? CurrentMemberId { get; init; }
}
