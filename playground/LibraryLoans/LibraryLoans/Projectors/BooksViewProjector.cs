using System.Collections.Immutable;

using Filin;

using LibraryLoans.Exceptions;
using LibraryLoans.ReadModels;

using static LibraryLoans.DomainEvents;

namespace LibraryLoans.Projectors;

[ProjectorId("BooksViewProjector")]
[QueryEventTypes(1, "CopyAddedToCatalog", "BookReserved", "ReservationCancelled")]
sealed partial class BooksViewProjector : IProjector<BooksView>
{
    public static BooksView Project(DcbEventSequenced domainEvent) => Apply(new BooksView(), domainEvent);

    public static BooksView Project(BooksView state, DcbEventSequenced domainEvent) => Apply(state, domainEvent);

    static BooksView Apply(BooksView state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.CopyAddedToCatalog evt => state with
            {
                Books = Upsert(state.Books, evt.BookId, b => b)
            },
            V1.BookReserved evt => state with
            {
                Books = Upsert(state.Books, evt.BookId, b => b with { ReservingMemberIds = b.ReservingMemberIds.Add(evt.MemberId) })
            },
            V1.ReservationCancelled evt => state with
            {
                Books = Update(state.Books, evt.BookId, b => b with { ReservingMemberIds = b.ReservingMemberIds.Remove(evt.MemberId) })
            },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };

    static ImmutableArray<BookView> Upsert(ImmutableArray<BookView> list, BookId id, Func<BookView, BookView> update)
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
        return list.Add(update(new BookView { Id = id }));
    }

    static ImmutableArray<BookView> Update(ImmutableArray<BookView> list, BookId id, Func<BookView, BookView> update)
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
