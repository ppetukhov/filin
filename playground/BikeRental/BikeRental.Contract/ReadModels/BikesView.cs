using System.Collections.Immutable;

namespace BikeRental.ReadModels;

/// <summary>
/// Read model containing a collection of all bikes in the fleet.
/// </summary>
public sealed record BikesView
{
    /// <summary>
    /// Gets the collection of bike view models.
    /// </summary>
    public ImmutableArray<BikeView> Bikes { get; init; } = [];
}
