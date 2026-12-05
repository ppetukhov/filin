using BikeRental.Exceptions;
using BikeRental.ReadModels;

using Filin;

using static BikeRental.DomainEvents;

namespace BikeRental.Projectors;

[ProjectorId("RentBikeStateProjector")]
[QueryEventTypes(1, "BikeAddedToFleet", "BikeRented", "BikeReturned", "BikeSentToRepair", "BikeRepaired")]
[QueryTagParameters(1, "bike")]
[QueryEventTypes(2, "BikeRented", "BikeReturned")]
[QueryTagParameters(2, "member")]
sealed partial class RentBikeStateProjector : IProjector<RentBikeState>
{
    public static RentBikeState Project(DcbEventSequenced domainEvent) => Apply(new RentBikeState(), domainEvent);

    public static RentBikeState Project(RentBikeState state, DcbEventSequenced domainEvent) => Apply(state, domainEvent);

    static RentBikeState Apply(RentBikeState state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.BikeAddedToFleet evt => state with
            {
                TargetBikeId = evt.BikeId,
                Status = BikeStatus.Available
            },
            V1.BikeRented evt => ApplyBikeRented(state, evt),
            V1.BikeReturned evt => ApplyBikeReturned(state, evt),
            V1.BikeSentToRepair evt => state with
            {
                TargetBikeId = evt.BikeId,
                Status = BikeStatus.InRepair
            },
            V1.BikeRepaired evt => state with
            {
                TargetBikeId = evt.BikeId,
                Status = BikeStatus.Available
            },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };

    static RentBikeState ApplyBikeRented(RentBikeState state, V1.BikeRented evt)
    {
        var isTargetBike = state.TargetBikeId.HasValue && state.TargetBikeId.Value == evt.BikeId;
        var newStatus = isTargetBike ? BikeStatus.Rented : state.Status;

        return state with
        {
            TargetBikeId = state.TargetBikeId ?? evt.BikeId,
            Status = newStatus,
            ActiveRentalsCount = state.ActiveRentalsCount + 1
        };
    }

    static RentBikeState ApplyBikeReturned(RentBikeState state, V1.BikeReturned evt)
    {
        var isTargetBike = state.TargetBikeId.HasValue && state.TargetBikeId.Value == evt.BikeId;
        var newStatus = isTargetBike ? BikeStatus.Available : state.Status;

        return state with
        {
            Status = newStatus,
            ActiveRentalsCount = Math.Max(0, state.ActiveRentalsCount - 1)
        };
    }
}
