using BikeRental.ReadModels;
using BikeRental.UseCases;

using Filin;

using static BikeRental.DomainEvents;

namespace BikeRental.Deciders;

[Decider]
sealed class ReturnBikeDecider : IDecider<ReturnBike, ReturnBikeState>
{
    public static DecideResult Decide(ReturnBike command) =>
        DomainErrors.Bike.NotRented(command.BikeId);

    public static DecideResult Decide(ReturnBike command, ReturnBikeState state)
    {
        if (state.Status != BikeStatus.Rented)
        {
            return DomainErrors.Bike.NotRented(command.BikeId);
        }

        if (state.CurrentMemberId != command.MemberId)
        {
            return DomainErrors.Bike.RentedByAnotherMember(command.BikeId, command.MemberId);
        }

        var bikeReturnedEvent = new V1.BikeReturned(command.BikeId, command.MemberId).ToDcbEvent(command);

        if (command.Damaged)
        {
            var bikeSentToRepairEvent = new V1.BikeSentToRepair(command.BikeId).ToDcbEvent(command);
            return (bikeReturnedEvent, bikeSentToRepairEvent);
        }

        return bikeReturnedEvent;
    }
}
