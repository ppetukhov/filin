using System.Collections.Immutable;

using Filin;

using static BikeRental.DomainEvents;

namespace BikeRental;

[Projector("BikeStateProjector", InMemoryOnly = true)]
[QueryEventTypes("BikeAddedToFleet", "BikeRented", "BikeReturned", "BikeSentToRepair", "BikeRepaired")]
[QueryTagParameters("bike")]
sealed partial class BikeStateProjector : IProjector<BikeState>
{
    public static BikeState Project(DcbEventSequenced domainEvent) =>
        Apply(new BikeState(), domainEvent);

    public static BikeState Project(DcbEventSequenced domainEvent, BikeState state) =>
        Apply(state, domainEvent);

    static BikeState Apply(BikeState state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.BikeAddedToFleet evt => state with { Statuses = state.Statuses.SetItem(evt.BikeId, BikeStatus.Available) },
            V1.BikeRented evt => state with { Statuses = state.Statuses.SetItem(evt.BikeId, BikeStatus.Rented) },
            V1.BikeReturned evt => state with { Statuses = state.Statuses.SetItem(evt.BikeId, BikeStatus.Available) },
            V1.BikeSentToRepair evt => state with { Statuses = state.Statuses.SetItem(evt.BikeId, BikeStatus.InRepair) },
            V1.BikeRepaired evt => state with { Statuses = state.Statuses.SetItem(evt.BikeId, BikeStatus.Available) },
            var evt => throw Unexpected(evt)
        };

    internal static InvalidOperationException Unexpected(object? payload) =>
        new($"Unexpected event type {payload?.GetType().Name}.");
}

[Projector("RentalStateProjector", InMemoryOnly = true)]
[QueryEventTypes(1, "BikeAddedToFleet", "BikeRented", "BikeReturned", "BikeSentToRepair", "BikeRepaired")]
[QueryTagParameters(1, "bike")]
[QueryEventTypes(2, "BikeRented", "BikeReturned")]
[QueryTagParameters(2, "member")]
sealed partial class RentalStateProjector : IProjector<RentalState>
{
    public static RentalState Project(DcbEventSequenced domainEvent) =>
        Apply(new RentalState(), domainEvent);

    public static RentalState Project(DcbEventSequenced domainEvent, RentalState state) =>
        Apply(state, domainEvent);

    static RentalState Apply(RentalState state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.BikeAddedToFleet evt => state with
            {
                Statuses = state.Statuses.SetItem(evt.BikeId, BikeStatus.Available)
            },
            V1.BikeRented evt => state with
            {
                Statuses = state.Statuses.SetItem(evt.BikeId, BikeStatus.Rented),
                Borrowers = state.Borrowers.SetItem(evt.BikeId, evt.MemberId),
                ActiveRentals = Increment(state.ActiveRentals, evt.MemberId)
            },
            V1.BikeReturned evt => state with
            {
                Statuses = state.Statuses.SetItem(evt.BikeId, BikeStatus.Available),
                Borrowers = state.Borrowers.Remove(evt.BikeId),
                ActiveRentals = Decrement(state.ActiveRentals, evt.MemberId)
            },
            V1.BikeSentToRepair evt => state with
            {
                Statuses = state.Statuses.SetItem(evt.BikeId, BikeStatus.InRepair)
            },
            V1.BikeRepaired evt => state with
            {
                Statuses = state.Statuses.SetItem(evt.BikeId, BikeStatus.Available)
            },
            var evt => throw BikeStateProjector.Unexpected(evt)
        };

    static ImmutableDictionary<string, int> Increment(ImmutableDictionary<string, int> counts, string memberId) =>
        counts.SetItem(memberId, counts.GetValueOrDefault(memberId) + 1);

    static ImmutableDictionary<string, int> Decrement(ImmutableDictionary<string, int> counts, string memberId) =>
        counts.SetItem(memberId, Math.Max(0, counts.GetValueOrDefault(memberId) - 1));
}
