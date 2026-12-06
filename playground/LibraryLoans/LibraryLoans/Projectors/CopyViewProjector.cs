using Filin;

using LibraryLoans.Exceptions;
using LibraryLoans.ReadModels;

using static LibraryLoans.DomainEvents;

namespace LibraryLoans.Projectors;

[ProjectorId("CopyViewProjector")]
[QueryEventTypes(1, "CopyAddedToCatalog", "CopyLent", "CopyReturned", "LoanRenewed")]
[QueryTagParameters(1, "copy")]
sealed partial class CopyViewProjector : IProjector<CopyView>
{
    public static CopyView Project(DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.CopyAddedToCatalog evt => new CopyView { Id = evt.CopyId, BookId = evt.BookId, BorrowerId = null },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };

    public static CopyView Project(CopyView state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.CopyAddedToCatalog evt => state with { Id = evt.CopyId, BookId = evt.BookId },
            V1.CopyLent evt => state with { BorrowerId = evt.MemberId, DueDate = evt.DueDate },
            V1.LoanRenewed evt => state with { DueDate = evt.NewDueDate },
            V1.CopyReturned => state with { BorrowerId = null, DueDate = null },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };
}
