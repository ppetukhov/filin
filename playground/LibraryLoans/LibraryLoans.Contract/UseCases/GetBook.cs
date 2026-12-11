using Filin;

using LibraryLoans.ReadModels;

namespace LibraryLoans.UseCases;

/// <summary>
/// Query to retrieve a book title and its active reservations.
/// </summary>
/// <param name="BookId">The unique identifier of the book title/work.</param>
public sealed partial record GetBook(
    [EventTag("book")] BookId BookId) : IQuery<BookView>;
