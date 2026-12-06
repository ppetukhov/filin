namespace LibraryLoans.ReadModels;

/// <summary>
/// Aggregated decision state required for processing loan renewals with Chained Reads.
/// </summary>
public sealed record RenewLoanState
{
    /// <summary>
    /// Gets the book title identifier associated with the copy.
    /// </summary>
    public BookId? BookId { get; init; }

    /// <summary>
    /// Gets the current borrower member identifier, or null if the copy is not lent.
    /// </summary>
    public MemberId? BorrowerId { get; init; }

    /// <summary>
    /// Gets the number of times this loan has been renewed.
    /// </summary>
    public int RenewalCount { get; init; }

    /// <summary>
    /// Gets a value indicating whether the borrowing member is currently suspended.
    /// </summary>
    public bool IsBorrowerSuspended { get; init; }

    /// <summary>
    /// Gets a value indicating whether the book work has active reservations.
    /// </summary>
    public bool HasBookReservations { get; init; }

    /// <summary>Gets the current return due date for the active loan, if lent.</summary>
    public DateOnly? DueDate { get; init; }
}
