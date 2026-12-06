using System.Collections.Immutable;

namespace LibraryLoans.ReadModels;

/// <summary>
/// Read model representing a book title and active reservations.
/// </summary>
public sealed record BookView
{
    /// <summary>Gets the book title identifier.</summary>
    public BookId Id { get; init; }

    /// <summary>Gets members holding active reservations for this book.</summary>
    public ImmutableHashSet<MemberId> ReservingMemberIds { get; init; } = [];
}
