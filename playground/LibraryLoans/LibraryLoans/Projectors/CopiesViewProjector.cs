using System.Collections.Immutable;

using Filin;

using LibraryLoans.Exceptions;
using LibraryLoans.ReadModels;

using static LibraryLoans.DomainEvents;

namespace LibraryLoans.Projectors;

[ProjectorId("CopiesViewProjector")]
[QueryEventTypes(1, "CopyAddedToCatalog", "CopyLent", "CopyReturned")]
sealed partial class CopiesViewProjector : IProjector<CopiesView>
{
    public static CopiesView Project(DcbEventSequenced domainEvent) => Apply(new CopiesView(), domainEvent);

    public static CopiesView Project(CopiesView state, DcbEventSequenced domainEvent) => Apply(state, domainEvent);

    static CopiesView Apply(CopiesView state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.CopyAddedToCatalog evt => state with
            {
                Copies = Upsert(state.Copies, evt.CopyId, c => c with { BookId = evt.BookId, BorrowerId = null, DueDate = null })
            },
            V1.CopyLent evt => state with
            {
                Copies = Update(state.Copies, evt.CopyId, c => c with { BorrowerId = evt.MemberId, DueDate = evt.DueDate })
            },
            V1.LoanRenewed evt => state with
            {
                Copies = Update(state.Copies, evt.CopyId, c => c with { DueDate = evt.NewDueDate })
            },
            V1.CopyReturned evt => state with
            {
                Copies = Update(state.Copies, evt.CopyId, c => c with { BorrowerId = null, DueDate = null })
            },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };

    static ImmutableArray<CopyView> Upsert(ImmutableArray<CopyView> list, CopyId id, Func<CopyView, CopyView> update)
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
        return list.Add(update(new CopyView { Id = id }));
    }

    static ImmutableArray<CopyView> Update(ImmutableArray<CopyView> list, CopyId id, Func<CopyView, CopyView> update)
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
