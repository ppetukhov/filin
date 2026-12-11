using BikeRental.ReadModels;

using Filin;

namespace BikeRental.UseCases;

/// <summary>
/// Represents a command to rent an available bike for a member.
/// </summary>
/// <param name="BikeId">The unique identifier of the target bike.</param>
/// <param name="MemberId">The unique identifier of the member renting the bike.</param>
public sealed partial record RentBike(
    [EventTag("bike")] BikeId BikeId,
    [EventTag("member")] MemberId MemberId) : ICommand<RentBikeState>;
