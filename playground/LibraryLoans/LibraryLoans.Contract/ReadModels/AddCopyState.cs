namespace LibraryLoans.ReadModels;

/// <summary>
/// State record tracking whether a copy is registered in the catalog.
/// </summary>
public sealed record AddCopyState
{
    /// <summary>
    /// Gets a value indicating whether the copy already exists in the catalog.
    /// </summary>
    public bool Exists { get; init; }
}
