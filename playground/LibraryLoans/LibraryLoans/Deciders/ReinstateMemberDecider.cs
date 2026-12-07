using Filin;

using LibraryLoans.ReadModels;
using LibraryLoans.UseCases;

using static LibraryLoans.DomainEvents;

namespace LibraryLoans.Deciders;

[Decider]
sealed class ReinstateMemberDecider : IDecider<ReinstateMember, MemberStatusState>
{
    public static DecideResult Decide(ReinstateMember command) =>
        DomainErrors.Member.NotSuspended(command.MemberId);

    public static DecideResult Decide(ReinstateMember command, MemberStatusState state)
    {
        if (!state.IsSuspended)
        {
            return DomainErrors.Member.NotSuspended(command.MemberId);
        }

        return new V1.MemberReinstated(command.MemberId).ToDcbEvent(command);
    }
}
