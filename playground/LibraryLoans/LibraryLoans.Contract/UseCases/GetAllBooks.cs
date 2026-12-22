using Filin;

using LibraryLoans.ReadModels;

namespace LibraryLoans.UseCases;

/// <summary>
/// Query to retrieve all registered book titles/works.
/// </summary>
public sealed partial record GetAllBooks : IQuery<BooksView>;
