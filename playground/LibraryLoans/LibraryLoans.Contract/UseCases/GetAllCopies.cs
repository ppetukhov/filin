using Filin;

using LibraryLoans.ReadModels;

namespace LibraryLoans.UseCases;

/// <summary>
/// Query to retrieve all physical book copies in the catalog.
/// </summary>
public sealed record GetAllCopies : IQuery<CopiesView>
{
    /// <inheritdoc/>
    public Tags GetTags() => [];
}
