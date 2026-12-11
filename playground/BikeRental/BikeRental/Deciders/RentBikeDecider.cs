using BikeRental.ReadModels;
using BikeRental.UseCases;

using Filin;

using static BikeRental.DomainEvents;

namespace BikeRental.Deciders;

[Decider]
sealed class RentBikeDecider : IDecider<RentBike, RentBikeState>
{
    const int MaxActiveRentals = 2;

    public static DecideResult Decide(RentBike command) =>
        DomainErrors.Bike.NotAvailable(command.BikeId);

    public static DecideResult Decide(RentBike command, RentBikeState state)
    {
        if (state.Status != BikeStatus.Available)
        {
            return DomainErrors.Bike.NotAvailable(command.BikeId);
        }

        if (state.ActiveRentalsCount >= MaxActiveRentals)
        {
            return DomainErrors.Member.LimitReached(command.MemberId, MaxActiveRentals);
        }

        return new V1.BikeRented(command.BikeId, command.MemberId).ToDcbEvent(command);
    }
}
