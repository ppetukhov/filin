using BikeRental.ReadModels;

using Filin;

namespace BikeRental.UseCases;

/// <summary>
/// Represents a command to send an available bike to repair.
/// </summary>
/// <param name="BikeId">The unique identifier of the target bike.</param>
public sealed partial record SendBikeToRepair([EventTag("bike")] BikeId BikeId) : ICommand<BikeStatusState>;
