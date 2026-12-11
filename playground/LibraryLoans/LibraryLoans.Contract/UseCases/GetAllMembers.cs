using Filin;

using LibraryLoans.ReadModels;

namespace LibraryLoans.UseCases;

/// <summary>
/// Query to retrieve all registered library members.
/// </summary>
public sealed record GetAllMembers : IQuery<MembersView>
{
    /// <inheritdoc/>
    public Tags GetTags() => [];
}
