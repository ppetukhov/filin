using BikeRental.ReadModels;

using Filin;

namespace BikeRental.UseCases;

/// <summary>
/// Represents a command to return a rented bike.
/// </summary>
/// <param name="BikeId">The unique identifier of the rented bike.</param>
/// <param name="MemberId">The unique identifier of the member returning the bike.</param>
/// <param name="Damaged">A value indicating whether the returned bike is damaged.</param>
public sealed partial record ReturnBike(
    [EventTag("bike")] BikeId BikeId,
    [EventTag("member")] MemberId MemberId,
    bool Damaged) : ICommand<ReturnBikeState>;
