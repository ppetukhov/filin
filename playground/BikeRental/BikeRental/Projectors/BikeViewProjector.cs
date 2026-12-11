using BikeRental.Exceptions;
using BikeRental.ReadModels;

using Filin;

using static BikeRental.DomainEvents;

namespace BikeRental.Projectors;

[ProjectorId("BikeViewProjector")]
[QueryEventTypes("BikeAddedToFleet", "BikeRented", "BikeReturned", "BikeSentToRepair", "BikeRepaired")]
[QueryTagParameters("bike")]
sealed partial class BikeViewProjector : IProjector<BikeView>
{
    public static BikeView Project(DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.BikeAddedToFleet evt => new BikeView { Id = evt.BikeId, Status = BikeStatus.Available, CurrentMemberId = null },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };

    public static BikeView Project(DcbEventSequenced domainEvent, BikeView state) =>
        domainEvent.Event.Payload switch
        {
            V1.BikeAddedToFleet evt => state with { Id = evt.BikeId, Status = BikeStatus.Available, CurrentMemberId = null },
            V1.BikeRented evt => state with { Status = BikeStatus.Rented, CurrentMemberId = evt.MemberId },
            V1.BikeReturned => state with { Status = BikeStatus.Available, CurrentMemberId = null },
            V1.BikeSentToRepair => state with { Status = BikeStatus.InRepair, CurrentMemberId = null },
            V1.BikeRepaired => state with { Status = BikeStatus.Available, CurrentMemberId = null },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };
}
