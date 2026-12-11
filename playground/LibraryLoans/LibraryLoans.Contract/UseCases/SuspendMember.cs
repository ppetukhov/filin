using Filin;

using LibraryLoans.ReadModels;

namespace LibraryLoans.UseCases;

/// <summary>
/// Command to suspend a member's borrowing privileges.
/// </summary>
/// <param name="MemberId">The unique identifier of the member to suspend.</param>
public sealed partial record SuspendMember(
    [EventTag("member")] MemberId MemberId) : ICommand<MemberStatusState>;
