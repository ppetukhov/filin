using Filin;

using LibraryLoans.ReadModels;

namespace LibraryLoans.UseCases;

/// <summary>
/// Command to renew an active loan for a copy.
/// </summary>
/// <remarks>
/// The borrower and book identifiers are derived from the copy's loan state through chained reads.
/// </remarks>
/// <param name="CopyId">The unique barcode identifier of the copy being renewed.</param>
/// <param name="Now">The timestamp representing the current time of execution.</param>
/// <param name="Days">The extension duration in days for the renewed loan.</param>
public sealed partial record RenewLoan(
    [EventTag("copy")] CopyId CopyId,
    DateTimeOffset Now,
    int Days) : ICommand<RenewLoanState>;
