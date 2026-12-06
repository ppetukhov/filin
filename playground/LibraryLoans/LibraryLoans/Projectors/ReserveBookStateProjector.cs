using Filin;

using LibraryLoans.Exceptions;
using LibraryLoans.ReadModels;

using static LibraryLoans.DomainEvents;

namespace LibraryLoans.Projectors;

[ProjectorId("ReserveBookStateProjector")]
[QueryEventTypes(1, "BookReserved", "ReservationCancelled")]
[QueryTagParameters(1, "book")]
sealed partial class ReserveBookStateProjector : IProjector<ReserveBookState>
{
    /// <summary>Projects domain events for book reservation state.</summary>
    public static ReserveBookState Project(DcbEventSequenced domainEvent) => Apply(new ReserveBookState(), domainEvent);

    /// <summary>Projects domain events into existing reservation state.</summary>
    public static ReserveBookState Project(ReserveBookState state, DcbEventSequenced domainEvent) => Apply(state, domainEvent);

    static ReserveBookState Apply(ReserveBookState state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.BookReserved evt => state with { ReservingMemberIds = state.ReservingMemberIds.Add(evt.MemberId) },
            V1.ReservationCancelled evt => state with { ReservingMemberIds = state.ReservingMemberIds.Remove(evt.MemberId) },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };
}
