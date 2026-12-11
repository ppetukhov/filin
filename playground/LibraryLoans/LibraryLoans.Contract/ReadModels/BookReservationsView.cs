namespace LibraryLoans.ReadModels;

/// <summary>
/// Read model representing book reservation queues.
/// </summary>
public sealed record BookReservationsView
{
    /// <summary>Gets the unique identifier of the book work.</summary>
    public BookId BookId { get; init; }

    /// <summary>Gets the ordered list of member identifiers waiting in reservation queue.</summary>
    public IReadOnlyList<MemberId> ReservingMemberIds { get; init; } = [];
}
