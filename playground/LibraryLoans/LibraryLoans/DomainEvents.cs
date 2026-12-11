using Filin;

namespace LibraryLoans;

/// <summary>
/// Contains domain event definitions for the Library Loans domain.
/// </summary>
static partial class DomainEvents
{
    internal static partial class V1
    {
        // Feature 1: Catalog & Loans
        [EventType("CopyAddedToCatalog")]
        public sealed record CopyAddedToCatalog(
            [EventTag("copy")] CopyId CopyId,
            [EventTag("book")] BookId BookId);

        [EventType("CopyLent")]
        public sealed record CopyLent(
            [EventTag("copy")] CopyId CopyId,
            [EventTag("member")] MemberId MemberId,
            DateOnly DueDate);

        [EventType("CopyReturned")]
        public sealed record CopyReturned(
            [EventTag("copy")] CopyId CopyId,
            [EventTag("member")] MemberId MemberId);

        // Feature 2: Renewals & Member Suspensions
        [EventType("LoanRenewed")]
        public sealed record LoanRenewed(
            [EventTag("copy")] CopyId CopyId, DateOnly NewDueDate);

        [EventType("MemberSuspended")]
        public sealed record MemberSuspended(
            [EventTag("member")] MemberId MemberId);

        [EventType("MemberReinstated")]
        public sealed record MemberReinstated(
            [EventTag("member")] MemberId MemberId);

        // Feature 3: Reservations
        [EventType("BookReserved")]
        public sealed record BookReserved(
            [EventTag("book")] BookId BookId,
            [EventTag("member")] MemberId MemberId);

        [EventType("ReservationCancelled")]
        public sealed record ReservationCancelled(
            [EventTag("book")] BookId BookId,
            [EventTag("member")] MemberId MemberId);
    }
}
