using BikeRental.Exceptions;
using BikeRental.ReadModels;

using Filin;

using static BikeRental.DomainEvents;

namespace BikeRental.Projectors;

[ProjectorId("ReturnBikeStateProjector")]
[QueryEventTypes("BikeAddedToFleet", "BikeRented", "BikeReturned", "BikeSentToRepair", "BikeRepaired")]
[QueryTagParameters("bike")]
sealed partial class ReturnBikeStateProjector : IProjector<ReturnBikeState>
{
    public static ReturnBikeState Project(DcbEventSequenced domainEvent) => Apply(new ReturnBikeState(), domainEvent);

    public static ReturnBikeState Project(DcbEventSequenced domainEvent, ReturnBikeState state) => Apply(state, domainEvent);

    static ReturnBikeState Apply(ReturnBikeState state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.BikeAddedToFleet => state with { Status = BikeStatus.Available, CurrentMemberId = null },
            V1.BikeRented evt => state with { Status = BikeStatus.Rented, CurrentMemberId = evt.MemberId },
            V1.BikeReturned => state with { Status = BikeStatus.Available, CurrentMemberId = null },
            V1.BikeSentToRepair => state with { Status = BikeStatus.InRepair, CurrentMemberId = null },
            V1.BikeRepaired => state with { Status = BikeStatus.Available, CurrentMemberId = null },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };
}
