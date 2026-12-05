using BikeRental.Exceptions;
using BikeRental.ReadModels;

using Filin;

using static BikeRental.DomainEvents;

namespace BikeRental.Projectors;

[ProjectorId("BikeStatusStateProjector")]
[QueryEventTypes("BikeAddedToFleet", "BikeRented", "BikeReturned", "BikeSentToRepair", "BikeRepaired")]
[QueryTagParameters("bike")]
sealed partial class BikeStatusStateProjector : IProjector<BikeStatusState>
{
    public static BikeStatusState Project(DcbEventSequenced domainEvent) => Apply(new BikeStatusState(), domainEvent);

    public static BikeStatusState Project(BikeStatusState state, DcbEventSequenced domainEvent) => Apply(state, domainEvent);

    static BikeStatusState Apply(BikeStatusState state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.BikeAddedToFleet => state with { Status = BikeStatus.Available },
            V1.BikeRented => state with { Status = BikeStatus.Rented },
            V1.BikeReturned => state with { Status = BikeStatus.Available },
            V1.BikeSentToRepair => state with { Status = BikeStatus.InRepair },
            V1.BikeRepaired => state with { Status = BikeStatus.Available },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };
}
