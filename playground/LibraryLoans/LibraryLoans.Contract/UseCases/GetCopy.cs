using Filin;

using LibraryLoans.ReadModels;

namespace LibraryLoans.UseCases;

/// <summary>
/// Query to retrieve details of a specific book copy.
/// </summary>
/// <param name="CopyId">The unique barcode identifier of the physical copy.</param>
public sealed partial record GetCopy(
    [EventTag("copy")] CopyId CopyId) : IQuery<CopyView>;
