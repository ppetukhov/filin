namespace LibraryLoans.ReadModels;

/// <summary>
/// Read model representing active loans held by a member.
/// </summary>
public sealed record MemberLoansView
{
    /// <summary>Gets the unique identifier of the member.</summary>
    public MemberId MemberId { get; init; }

    /// <summary>Gets the active copy identifiers currently borrowed by this member.</summary>
    public IReadOnlyList<CopyId> BorrowedCopyIds { get; init; } = [];
}
