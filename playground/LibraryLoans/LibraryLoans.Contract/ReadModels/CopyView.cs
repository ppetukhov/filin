namespace LibraryLoans.ReadModels;

/// <summary>
/// Read model representing an individual physical book copy.
/// </summary>
public sealed record CopyView
{
    /// <summary>Gets the copy barcode identifier.</summary>
    public CopyId Id { get; init; }

    /// <summary>Gets the associated book title identifier.</summary>
    public BookId BookId { get; init; }

    /// <summary>Gets the borrowing member identifier if currently lent.</summary>
    public MemberId? BorrowerId { get; init; }

    /// <summary>Gets the due date for the copy if currently lent.</summary>
    public DateOnly? DueDate { get; init; }
}
