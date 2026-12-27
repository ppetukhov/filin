namespace LibraryLoans.ReadModels;

/// <summary>
/// State record for the copy loan stage of loan renewal decisions.
/// </summary>
public sealed record CopyLoanState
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

    /// <summary>Gets the current return due date for the active loan, if lent.</summary>
    public DateOnly? DueDate { get; init; }
}
