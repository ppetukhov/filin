using Filin;

using LibraryLoans.ReadModels;

namespace LibraryLoans.UseCases;

/// <summary>
/// Command to cancel a book title reservation for a member.
/// </summary>
/// <param name="BookId">The unique identifier of the book title/work.</param>
/// <param name="MemberId">The unique identifier of the member cancelling the reservation.</param>
public sealed partial record CancelReservation(
    [EventTag("book")] BookId BookId,
    [EventTag("member")] MemberId MemberId) : ICommand<ReserveBookState>;
