using Filin;

using LibraryLoans.ReadModels;
using LibraryLoans.UseCases;

using static LibraryLoans.DomainEvents;

namespace LibraryLoans.Deciders;

[Decider]
sealed class SuspendMemberDecider : IDecider<SuspendMember, MemberStatusState>
{
    public static DecideResult Decide(SuspendMember command) =>
        new V1.MemberSuspended(command.MemberId).ToDcbEvent(command);

    public static DecideResult Decide(SuspendMember command, MemberStatusState state)
    {
        return state.IsSuspended
            ? DomainErrors.Member.IsSuspended(command.MemberId)
            : (DecideResult)new V1.MemberSuspended(command.MemberId).ToDcbEvent(command);
    }
}
