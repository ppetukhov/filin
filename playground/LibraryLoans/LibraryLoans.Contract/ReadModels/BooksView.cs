using System.Collections.Immutable;

namespace LibraryLoans.ReadModels;

/// <summary>
/// Read model containing a collection of all registered book titles/works.
/// </summary>
public sealed record BooksView
{
    /// <summary>Gets the collection of book view models.</summary>
    public ImmutableArray<BookView> Books { get; init; } = [];
}
