using System.Collections.Immutable;

using BikeRental.Exceptions;
using BikeRental.ReadModels;

using Filin;

using static BikeRental.DomainEvents;

namespace BikeRental.Projectors;

[ProjectorId("BikesViewProjector")]
[QueryEventTypes("BikeAddedToFleet", "BikeRented", "BikeReturned", "BikeSentToRepair", "BikeRepaired")]
sealed partial class BikesViewProjector : IProjector<BikesView>
{
    public static BikesView Project(DcbEventSequenced domainEvent) =>
        Apply(new BikesView { Bikes = [] }, domainEvent);

    public static BikesView Project(BikesView state, DcbEventSequenced domainEvent) =>
        Apply(state, domainEvent);

    static BikesView Apply(BikesView state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.BikeAddedToFleet evt => state with
            {
                Bikes = Upsert(state.Bikes, evt.BikeId, b => b with { Status = BikeStatus.Available, CurrentMemberId = null })
            },
            V1.BikeRented evt => state with
            {
                Bikes = Update(state.Bikes, evt.BikeId, b => b with { Status = BikeStatus.Rented, CurrentMemberId = evt.MemberId })
            },
            V1.BikeReturned evt => state with
            {
                Bikes = Update(state.Bikes, evt.BikeId, b => b with { Status = BikeStatus.Available, CurrentMemberId = null })
            },
            V1.BikeSentToRepair evt => state with
            {
                Bikes = Update(state.Bikes, evt.BikeId, b => b with { Status = BikeStatus.InRepair, CurrentMemberId = null })
            },
            V1.BikeRepaired evt => state with
            {
                Bikes = Update(state.Bikes, evt.BikeId, b => b with { Status = BikeStatus.Available, CurrentMemberId = null })
            },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };

    static ImmutableArray<BikeView> Upsert(ImmutableArray<BikeView> list, BikeId id, Func<BikeView, BikeView> update)
    {
        var idx = -1;

        foreach (var item in list)
        {
            idx++;

            if (item.Id == id)
            {
                return list.SetItem(idx, update(item));
            }
        }

        return list.Add(update(new BikeView { Id = id, Status = BikeStatus.Unknown }));
    }

    static ImmutableArray<BikeView> Update(ImmutableArray<BikeView> list, BikeId id, Func<BikeView, BikeView> update)
    {
        var idx = -1;

        foreach (var item in list)
        {
            idx++;

            if (item.Id == id)
            {
                return list.SetItem(idx, update(item));
            }
        }

        return list;
    }
}
