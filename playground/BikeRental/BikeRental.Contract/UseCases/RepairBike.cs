using BikeRental.ReadModels;

using Filin;

namespace BikeRental.UseCases;

/// <summary>
/// Represents a command to complete repairs on a bike.
/// </summary>
/// <param name="BikeId">The unique identifier of the target bike.</param>
public sealed partial record RepairBike([EventTag("bike")] BikeId BikeId) : ICommand<BikeStatusState>;
