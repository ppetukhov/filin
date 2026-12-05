using BikeRental.Exceptions;
using BikeRental.ReadModels;

using Filin;

using static BikeRental.DomainEvents;

namespace BikeRental.Projectors;

[ProjectorId("MemberRentalsViewProjector")]
[QueryEventTypes("BikeRented", "BikeReturned")]
[QueryTagParameters("member")]
sealed partial class MemberRentalsViewProjector : IProjector<MemberRentalsView>
{
    public static MemberRentalsView Project(DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.BikeRented evt => new MemberRentalsView { MemberId = evt.MemberId, RentedBikeIds = [evt.BikeId] },
            V1.BikeReturned evt => new MemberRentalsView { MemberId = evt.MemberId, RentedBikeIds = [] },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };

    public static MemberRentalsView Project(MemberRentalsView state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.BikeRented evt => state with { MemberId = evt.MemberId, RentedBikeIds = state.RentedBikeIds.Add(evt.BikeId) },
            V1.BikeReturned evt => state with { MemberId = evt.MemberId, RentedBikeIds = state.RentedBikeIds.Remove(evt.BikeId) },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };
}
