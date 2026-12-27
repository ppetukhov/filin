namespace LibraryLoans.ReadModels;

/// <summary>
/// Composite decision state required for processing loan renewals with chained reads.
/// </summary>
public sealed record RenewLoanState
{
    /// <summary>
    /// Gets the composite state of the copy loan stage projected from copy events.
    /// </summary>
    public CopyLoanState? Copy { get; init; }

    /// <summary>
    /// Gets the composite state of the borrower status stage projected from member events.
    /// </summary>
    public MemberStatusState? Member { get; init; }

    /// <summary>
    /// Gets the composite state of the book reservations stage projected from book events.
    /// </summary>
    public ReserveBookState? Book { get; init; }
}
