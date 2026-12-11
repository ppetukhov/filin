using System.Collections.Immutable;

namespace LibraryLoans.ReadModels;

/// <summary>
/// Read model representing a member's account status and active loans.
/// </summary>
public sealed record MemberView
{
    /// <summary>Gets the member identifier.</summary>
    public MemberId Id { get; init; }

    /// <summary>Gets a value indicating whether the member is suspended.</summary>
    public bool IsSuspended { get; init; }

    /// <summary>Gets the set of active copy identifiers borrowed by this member.</summary>
    public ImmutableHashSet<CopyId> ActiveCopyIds { get; init; } = [];
}
