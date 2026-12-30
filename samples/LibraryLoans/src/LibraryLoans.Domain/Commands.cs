using Filin;

namespace LibraryLoans;

public sealed partial record AddCopyToCatalog(
    [EventTag("copy")] string CopyId,
    string BookId) : ICommand<CatalogState>;

public sealed partial record LendCopy(
    [EventTag("copy")] string CopyId,
    [EventTag("member")] string MemberId) : ICommand<LendingState>;

public sealed partial record ReturnCopy(
    [EventTag("copy")] string CopyId,
    [EventTag("member")] string MemberId) : ICommand<LendingState>;

public sealed partial record RenewLoan(
    [EventTag("copy")] string CopyId) : ICommand<RenewLoanState>;

public sealed partial record SuspendMember(
    [EventTag("member")] string MemberId) : ICommand<MemberStatusState>;

public sealed partial record ReinstateMember(
    [EventTag("member")] string MemberId) : ICommand<MemberStatusState>;

public sealed partial record ReserveBook(
    [EventTag("book")] string BookId,
    string MemberId) : ICommand<BookReservationsState>;

public sealed partial record CancelReservation(
    [EventTag("book")] string BookId,
    string MemberId) : ICommand<BookReservationsState>;
