namespace LibraryLoans.ReadModels;

/// <summary>
/// State record for processing copy returns.
/// </summary>
public sealed record ReturnCopyState
{
    /// <summary>Gets the identifier of the member who borrowed the copy, or null if copy is not lent.</summary>
    public MemberId? BorrowerId { get; init; }
}
