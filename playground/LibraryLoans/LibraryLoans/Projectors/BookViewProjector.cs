using Filin;

using LibraryLoans.Exceptions;
using LibraryLoans.ReadModels;

using static LibraryLoans.DomainEvents;

namespace LibraryLoans.Projectors;

[ProjectorId("BookViewProjector")]
[QueryEventTypes(1, "BookReserved", "ReservationCancelled")]
[QueryTagParameters(1, "book")]
sealed partial class BookViewProjector : IProjector<BookView>
{
    public static BookView Project(DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.BookReserved evt => new BookView { Id = evt.BookId, ReservingMemberIds = [evt.MemberId] },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };

    public static BookView Project(DcbEventSequenced domainEvent, BookView state) =>
        domainEvent.Event.Payload switch
        {
            V1.BookReserved evt => state with { Id = evt.BookId, ReservingMemberIds = state.ReservingMemberIds.Add(evt.MemberId) },
            V1.ReservationCancelled evt => state with { Id = evt.BookId, ReservingMemberIds = state.ReservingMemberIds.Remove(evt.MemberId) },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };
}
