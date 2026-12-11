using Filin;

namespace LibraryLoans.ReadModels;

/// <summary>
/// Command to lend an available book copy to a member.
/// </summary>
/// <param name="CopyId">The unique identifier of the copy being borrowed.</param>
/// <param name="MemberId">The unique identifier of the borrowing member.</param>
/// <param name="DueDate">The return due date for the borrowed copy.</param>
public sealed partial record LendCopy(
    [EventTag("copy")] CopyId CopyId,
    [EventTag("member")] MemberId MemberId,
    DateOnly DueDate) : ICommand<LendCopyState>;
