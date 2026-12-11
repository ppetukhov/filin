using BikeRental.ReadModels;

using Filin;

namespace BikeRental.UseCases;

/// <summary>
/// Represents a query to retrieve all bikes in the fleet.
/// </summary>
public sealed record GetAllBikes : IQuery<BikesView>
{
    /// <inheritdoc/>
    public Tags GetTags() => [];
}
