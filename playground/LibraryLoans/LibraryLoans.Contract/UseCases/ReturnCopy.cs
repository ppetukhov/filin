using Filin;

namespace LibraryLoans.ReadModels;

/// <summary>
/// Command to return a borrowed copy to the library.
/// </summary>
/// <param name="CopyId">The unique identifier of the copy being returned.</param>
/// <param name="MemberId">The unique identifier of the member returning the copy.</param>
public sealed partial record ReturnCopy(
    [EventTag("copy")] CopyId CopyId,
    [EventTag("member")] MemberId MemberId) : ICommand<ReturnCopyState>;
