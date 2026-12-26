using Filin;

using LibraryLoans.Exceptions;
using LibraryLoans.ReadModels;

using static LibraryLoans.DomainEvents;

namespace LibraryLoans.Projectors;

[Projector("MemberStatusStateProjector", InMemoryOnly = true)]
[QueryEventTypes(1, "MemberSuspended", "MemberReinstated")]
[QueryTagParameters(1, "member")]
sealed partial class MemberStatusStateProjector : IProjector<MemberStatusState>
{
    public static MemberStatusState Project(DcbEventSequenced domainEvent) => Apply(new MemberStatusState(), domainEvent);

    public static MemberStatusState Project(DcbEventSequenced domainEvent, MemberStatusState state) => Apply(state, domainEvent);

    static MemberStatusState Apply(MemberStatusState state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.MemberSuspended => state with { IsSuspended = true },
            V1.MemberReinstated => state with { IsSuspended = false },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };
}
