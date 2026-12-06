using System.Collections.Immutable;

namespace LibraryLoans.ReadModels;

/// <summary>
/// Read model containing a collection of all registered library members.
/// </summary>
public sealed record MembersView
{
    /// <summary>Gets the collection of member view models.</summary>
    public ImmutableArray<MemberView> Members { get; init; } = [];
}
