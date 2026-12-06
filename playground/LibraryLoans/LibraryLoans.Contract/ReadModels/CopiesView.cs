using System.Collections.Immutable;

namespace LibraryLoans.ReadModels;

/// <summary>
/// Read model containing a collection of all copies in the library catalog.
/// </summary>
public sealed record CopiesView
{
    /// <summary>Gets the collection of copy view models.</summary>
    public ImmutableArray<CopyView> Copies { get; init; } = [];
}
