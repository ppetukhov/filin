using Filin;

using LibraryLoans.ReadModels;

namespace LibraryLoans.UseCases;

/// <summary>
/// Command to reinstate a suspended member's borrowing privileges.
/// </summary>
/// <param name="MemberId">The unique identifier of the member to reinstate.</param>
public sealed partial record ReinstateMember(
    [EventTag("member")] MemberId MemberId) : ICommand<MemberStatusState>;
