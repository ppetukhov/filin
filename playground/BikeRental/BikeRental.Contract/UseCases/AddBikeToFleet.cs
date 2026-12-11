using BikeRental.ReadModels;

using Filin;

namespace BikeRental.UseCases;

/// <summary>
/// Represents a command to add a new bike to the rental fleet.
/// </summary>
/// <param name="BikeId">The unique identifier of the new bike.</param>
public sealed partial record AddBikeToFleet([EventTag("bike")] BikeId BikeId) : ICommand<BikeStatusState>;
