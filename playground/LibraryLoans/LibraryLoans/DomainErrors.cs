using Filin;

namespace LibraryLoans;

/// <summary>
/// Centralized factory for declaring strongly-typed business rule domain errors.
/// </summary>
public static class DomainErrors
{
    /// <summary>
    /// Domain errors related to physical copy management.
    /// </summary>
#pragma warning disable CA1034 // Nested types should not be visible
    public static class Copy
#pragma warning restore CA1034 // Nested types should not be visible
    {
        /// <summary>Creates error when copy already exists in catalog.</summary>
        public static DecideResult AlreadyExists(CopyId copyId) =>
            ("COPY_ALREADY_EXISTS", $"Copy '{copyId}' already exists in catalog.");

        /// <summary>Creates error when attempting operations on a non-lent copy.</summary>
        public static DecideResult NotLent(CopyId copyId) =>
            ("COPY_NOT_LENT", $"Copy '{copyId}' is not currently lent.");

        /// <summary>Creates error when copy is not registered in catalog.</summary>
        public static DecideResult NotExists(CopyId copyId) =>
            ("COPY_NOT_EXISTS", $"Copy '{copyId}' does not exist in catalog.");

        /// <summary>Creates error when copy is already lent to a member.</summary>
        public static DecideResult AlreadyLent(CopyId copyId) =>
            ("COPY_ALREADY_LENT", $"Copy '{copyId}' is already lent.");

        /// <summary>Creates error when return is attempted by a different member.</summary>
        public static DecideResult BorrowerMismatch(CopyId copyId, MemberId memberId) =>
            ("COPY_BORROWER_MISMATCH", $"Copy '{copyId}' was not borrowed by member '{memberId}'.");
    }

    /// <summary>
    /// Domain errors related to active loan policies.
    /// </summary>
    internal static class Loan
    {
        /// <summary>Creates error when renewal count limit is reached.</summary>
        public static DecideResult AlreadyRenewedTwice(CopyId copyId) =>
            ("LOAN_ALREADY_RENEWED_TWICE", $"Loan for copy '{copyId}' was already renewed twice.");
    }

    /// <summary>
    /// Domain errors related to member account status and limits.
    /// </summary>
    internal static class Member
    {
        /// <summary>Creates error when suspended member attempts borrowing or renewal.</summary>
        public static DecideResult IsSuspended(MemberId memberId) =>
            ("MEMBER_SUSPENDED", $"Member '{memberId}' is currently suspended.");

        /// <summary>Creates error when attempting to reinstate a member who is not suspended.</summary>
        public static DecideResult NotSuspended(MemberId memberId) =>
            ("MEMBER_NOT_SUSPENDED", $"Member '{memberId}' is not currently suspended.");

        /// <summary>Creates error when member reaches maximum concurrent loan limit (3).</summary>
        public static DecideResult TooManyLoans(MemberId memberId) =>
            ("MEMBER_TOO_MANY_LOANS", $"Member '{memberId}' already holds maximum allowed copies (3).");
    }

    /// <summary>
    /// Domain errors related to book works and reservations.
    /// </summary>
    internal static class Book
    {
        /// <summary>Creates error when copy operations conflict with active reservations.</summary>
        public static DecideResult IsReserved(BookId bookId) =>
            ("BOOK_IS_RESERVED", $"Book work '{bookId}' has active reservations.");

        /// <summary>Creates error when attempting to cancel a reservation that does not exist for the member.</summary>
        public static DecideResult NotReservedByMember(BookId bookId, MemberId memberId) =>
            ("BOOK_NOT_RESERVED_BY_MEMBER", $"Book '{bookId}' is not reserved by member '{memberId}'.");

        /// <summary>Creates error when member has already reserved the book.</summary>
        public static DecideResult AlreadyReservedByMember(BookId bookId, MemberId memberId) =>
            ("BOOK_ALREADY_RESERVED_BY_MEMBER", $"Book '{bookId}' has already been reserved by member '{memberId}'.");
    }
}
