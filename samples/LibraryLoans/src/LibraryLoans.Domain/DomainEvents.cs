using Filin;

namespace LibraryLoans;

public static partial class DomainEvents
{
    public static partial class V1
    {
        [EventType("CopyAddedToCatalog")]
        public sealed record CopyAddedToCatalog(
            [EventTag("copy")] string CopyId,
            [EventTag("book")] string BookId);

        [EventType("CopyLent")]
        public sealed record CopyLent(
            [EventTag("copy")] string CopyId,
            [EventTag("member")] string MemberId);

        [EventType("CopyReturned")]
        public sealed record CopyReturned(
            [EventTag("copy")] string CopyId,
            [EventTag("member")] string MemberId);

        [EventType("LoanRenewed")]
        public sealed record LoanRenewed([EventTag("copy")] string CopyId);

        [EventType("MemberSuspended")]
        public sealed record MemberSuspended([EventTag("member")] string MemberId);

        [EventType("MemberReinstated")]
        public sealed record MemberReinstated([EventTag("member")] string MemberId);

        [EventType("BookReserved")]
        public sealed record BookReserved(
            [EventTag("book")] string BookId,
            [EventTag("member")] string MemberId);

        [EventType("ReservationCancelled")]
        public sealed record ReservationCancelled(
            [EventTag("book")] string BookId,
            [EventTag("member")] string MemberId);
    }
}
