using Filin;

using LibraryLoans.Exceptions;
using LibraryLoans.ReadModels;

using static LibraryLoans.DomainEvents;

namespace LibraryLoans.Projectors;

[ProjectorId("MemberViewProjector")]
[QueryEventTypes(1, "CopyLent", "CopyReturned", "MemberSuspended", "MemberReinstated")]
[QueryTagParameters(1, "member")]
sealed partial class MemberViewProjector : IProjector<MemberView>
{
    public static MemberView Project(DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.CopyLent evt => new MemberView { Id = evt.MemberId, ActiveCopyIds = [evt.CopyId] },
            V1.MemberSuspended evt => new MemberView { Id = evt.MemberId, IsSuspended = true },
            V1.MemberReinstated evt => new MemberView { Id = evt.MemberId, IsSuspended = false },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };

    public static MemberView Project(DcbEventSequenced domainEvent, MemberView state) =>
        domainEvent.Event.Payload switch
        {
            V1.CopyLent evt => state with { Id = evt.MemberId, ActiveCopyIds = state.ActiveCopyIds.Add(evt.CopyId) },
            V1.CopyReturned evt => state with { Id = evt.MemberId, ActiveCopyIds = state.ActiveCopyIds.Remove(evt.CopyId) },
            V1.MemberSuspended => state with { IsSuspended = true },
            V1.MemberReinstated => state with { IsSuspended = false },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };
}
