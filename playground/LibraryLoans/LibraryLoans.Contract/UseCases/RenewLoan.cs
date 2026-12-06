using Filin;

using LibraryLoans.ReadModels;

namespace LibraryLoans.UseCases;

/// <summary>
/// Command to renew an active loan for a copy.
/// </summary>
/// <param name="CopyId">The unique barcode identifier of the copy being renewed.</param>
/// <param name="MemberId">The unique identifier of the borrowing member.</param>
/// <param name="BookId">The unique identifier of the book title/work.</param>
/// <param name="Now">The timestamp representing the current time of execution.</param>
/// <param name="Days">The extension duration in days for the renewed loan.</param>
public sealed partial record RenewLoan(
    [EventTag("copy")] CopyId CopyId,
    [EventTag("member")] MemberId MemberId,
    [EventTag("book")] BookId BookId,
    DateTimeOffset Now,
    int Days) : ICommand<RenewLoanState>;
