using Filin;

using LibraryLoans.ReadModels;

namespace LibraryLoans.UseCases;

/// <summary>
/// Command to register a new physical book copy into the library catalog.
/// </summary>
/// <param name="CopyId">The unique barcode identifier of the physical copy.</param>
/// <param name="BookId">The unique identifier of the book title/work.</param>
public sealed partial record AddCopyToCatalog(
    [EventTag("copy")] CopyId CopyId,
    [EventTag("book")] BookId BookId) : ICommand<AddCopyState>;
