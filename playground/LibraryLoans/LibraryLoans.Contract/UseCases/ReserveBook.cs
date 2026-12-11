using Filin;

using LibraryLoans.ReadModels;

namespace LibraryLoans.UseCases;

/// <summary>
/// Command to place a reservation on a book title for a member.
/// </summary>
/// <param name="BookId">The unique identifier of the book work being reserved.</param>
/// <param name="MemberId">The unique identifier of the reserving member.</param>
public sealed partial record ReserveBook(
    [EventTag("book")] BookId BookId,
    [EventTag("member")] MemberId MemberId) : ICommand<ReserveBookState>;
