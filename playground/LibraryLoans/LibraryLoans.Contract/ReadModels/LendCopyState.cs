using System.Collections.Immutable;

namespace LibraryLoans.ReadModels;

/// <summary>
/// State record for validating copy lending rules.
/// </summary>
public sealed record LendCopyState
{
    /// <summary>Gets the unique identifier of the target copy.</summary>
    public CopyId? TargetCopyId { get; init; }

    /// <summary>Gets a value indicating whether the copy is registered in catalog.</summary>
    public bool Exists { get; init; }

    /// <summary>Gets a value indicating whether the copy is currently lent.</summary>
    public bool IsLent { get; init; }

    /// <summary>Gets the count of active loans held by the borrowing member.</summary>
    public ImmutableDictionary<MemberId, int> MemberActiveLoansCount { get; init; } = [];

    /// <summary>Gets a value indicating whether the member is currently suspended.</summary>
    public bool IsBorrowerSuspended { get; init; }

    /// <summary>The return due date for the borrowed copy.</summary>
    public DateOnly? DueDate { get; init; }
}
