using Filin;

using LibraryLoans.Exceptions;
using LibraryLoans.ReadModels;

using static LibraryLoans.DomainEvents;

namespace LibraryLoans.Projectors;

[ProjectorId("RenewLoanStateProjector")]
[QueryEventTypes(1, "CopyAddedToCatalog", "CopyLent", "CopyReturned", "LoanRenewed")]
[QueryTagParameters(1, "copy")]
[QueryEventTypes(2, "MemberSuspended", "MemberReinstated")]
[QueryTagParameters(2, "member")]
[QueryEventTypes(3, "BookReserved", "ReservationCancelled")]
[QueryTagParameters(3, "book")]
sealed partial class RenewLoanStateProjector : IProjector<RenewLoanState>
{
    public static RenewLoanState Project(DcbEventSequenced domainEvent) => Apply(new RenewLoanState(), domainEvent);

    public static RenewLoanState Project(RenewLoanState state, DcbEventSequenced domainEvent) => Apply(state, domainEvent);

    static RenewLoanState Apply(RenewLoanState state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.CopyAddedToCatalog evt => state with { BookId = evt.BookId },
            V1.CopyLent evt => state with { BorrowerId = evt.MemberId, RenewalCount = 0, DueDate = evt.DueDate },
            V1.CopyReturned => state with { BorrowerId = null, RenewalCount = 0, DueDate = null, },
            V1.LoanRenewed evt => state with { RenewalCount = state.RenewalCount + 1, DueDate = evt.NewDueDate },
            V1.MemberSuspended => state with { IsBorrowerSuspended = true },
            V1.MemberReinstated => state with { IsBorrowerSuspended = false },
            V1.BookReserved => state with { HasBookReservations = true },
            V1.ReservationCancelled => state with { HasBookReservations = false },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };
}
