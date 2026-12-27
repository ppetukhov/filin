using Filin;

using LibraryLoans.Exceptions;
using LibraryLoans.ReadModels;

using static LibraryLoans.DomainEvents;

namespace LibraryLoans.Projectors;

[Projector("CopyLoanStateProjector")]
[QueryEventTypes(1, "CopyAddedToCatalog", "CopyLent", "CopyReturned", "LoanRenewed")]
[QueryTagParameters(1, "copy")]
sealed partial class CopyLoanStateProjector : IProjector<CopyLoanState>
{
    public static CopyLoanState Project(DcbEventSequenced domainEvent) => Apply(new CopyLoanState(), domainEvent);

    public static CopyLoanState Project(DcbEventSequenced domainEvent, CopyLoanState state) => Apply(state, domainEvent);

    static CopyLoanState Apply(CopyLoanState state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.CopyAddedToCatalog evt => state with { BookId = evt.BookId },
            V1.CopyLent evt => state with { BorrowerId = evt.MemberId, RenewalCount = 0, DueDate = evt.DueDate },
            V1.CopyReturned => state with { BorrowerId = null, RenewalCount = 0, DueDate = null },
            V1.LoanRenewed evt => state with { RenewalCount = state.RenewalCount + 1, DueDate = evt.NewDueDate },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };
}
