using Filin;

namespace LibraryLoans;

static class DomainErrors
{
    internal static class Copy
    {
        internal static DecideResult AlreadyInCatalog(string copyId) =>
            ("COPY_ALREADY_IN_CATALOG", $"Copy '{copyId}' is already in the catalog.");

        internal static DecideResult NotInCatalog(string copyId) =>
            ("COPY_NOT_IN_CATALOG", $"Copy '{copyId}' is not in the catalog.");

        internal static DecideResult NotAvailable(string copyId) =>
            ("COPY_NOT_AVAILABLE", $"Copy '{copyId}' is not available.");

        internal static DecideResult NotLent(string copyId) =>
            ("COPY_NOT_LENT", $"Copy '{copyId}' is not lent.");

        internal static DecideResult LentToAnotherMember(string copyId) =>
            ("COPY_LENT_TO_ANOTHER_MEMBER", $"Copy '{copyId}' is lent to another member.");
    }

    internal static class Loan
    {
        internal static DecideResult AlreadyRenewedTwice(string copyId) =>
            ("LOAN_ALREADY_RENEWED_TWICE", $"Loan for copy '{copyId}' was already renewed twice.");
    }

    internal static class Member
    {
        internal static DecideResult TooManyLoans(string memberId) =>
            ("MEMBER_TOO_MANY_LOANS", $"Member '{memberId}' already borrows three copies.");

        internal static DecideResult Suspended(string memberId) =>
            ("MEMBER_SUSPENDED", $"Member '{memberId}' is suspended.");

        internal static DecideResult AlreadySuspended(string memberId) =>
            ("MEMBER_ALREADY_SUSPENDED", $"Member '{memberId}' is already suspended.");

        internal static DecideResult NotSuspended(string memberId) =>
            ("MEMBER_NOT_SUSPENDED", $"Member '{memberId}' is not suspended.");
    }

    internal static class Book
    {
        internal static DecideResult IsReserved(string bookId) =>
            ("BOOK_IS_RESERVED", $"Book '{bookId}' is reserved.");

        internal static DecideResult AlreadyReserved(string bookId, string memberId) =>
            ("BOOK_ALREADY_RESERVED", $"Member '{memberId}' already reserved book '{bookId}'.");

        internal static DecideResult NotReserved(string bookId, string memberId) =>
            ("BOOK_NOT_RESERVED", $"Member '{memberId}' has not reserved book '{bookId}'.");
    }
}
