using System.Collections.Immutable;

namespace LibraryLoans.ReadModels;

/// <summary>
/// State record tracking reservations placed on a book title.
/// </summary>
public sealed record ReserveBookState
{
    /// <summary>Gets the collection of member identifiers who currently hold reservations for this book.</summary>
    public ImmutableHashSet<MemberId> ReservingMemberIds { get; init; } = [];
}
