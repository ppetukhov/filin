using BikeRental.ReadModels;

using Filin;

namespace BikeRental.UseCases;

/// <summary>
/// Represents a query to retrieve all bikes in the fleet.
/// </summary>
public sealed partial record GetAllBikes : IQuery<BikesView>;
