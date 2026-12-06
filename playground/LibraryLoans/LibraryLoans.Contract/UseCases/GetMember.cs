using Filin;

using LibraryLoans.ReadModels;

namespace LibraryLoans.UseCases;

/// <summary>
/// Query to retrieve a member's account status and active loans.
/// </summary>
/// <param name="MemberId">The unique identifier of the library member.</param>
public sealed partial record GetMember(
    [EventTag("member")] MemberId MemberId) : IQuery<MemberView>;
