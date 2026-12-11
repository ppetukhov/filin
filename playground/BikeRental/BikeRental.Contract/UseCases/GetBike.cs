using BikeRental.ReadModels;

using Filin;

namespace BikeRental.UseCases;

/// <summary>
/// Represents a query to retrieve a single bike by its identifier.
/// </summary>
/// <param name="BikeId">The unique identifier of the target bike.</param>
public sealed partial record GetBike([EventTag("bike")] BikeId BikeId) : IQuery<BikeView>;
