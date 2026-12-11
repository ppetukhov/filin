using System.Collections.Immutable;

using Filin;

using LibraryLoans.Exceptions;
using LibraryLoans.ReadModels;

using static LibraryLoans.DomainEvents;

namespace LibraryLoans.Projectors;

[ProjectorId("MembersViewProjector")]
[QueryEventTypes("CopyLent", "CopyReturned", "MemberSuspended", "MemberReinstated", "BookReserved", "ReservationCancelled")]
sealed partial class MembersViewProjector : IProjector<MembersView>
{
    public static MembersView Project(DcbEventSequenced domainEvent) => Apply(new MembersView(), domainEvent);

    public static MembersView Project(DcbEventSequenced domainEvent, MembersView state) => Apply(state, domainEvent);

    static MembersView Apply(MembersView state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.CopyLent evt => state with
            {
                Members = Upsert(state.Members, evt.MemberId, m => m with { ActiveCopyIds = m.ActiveCopyIds.Add(evt.CopyId) })
            },
            V1.CopyReturned evt => state with
            {
                Members = Update(state.Members, evt.MemberId, m => m with { ActiveCopyIds = m.ActiveCopyIds.Remove(evt.CopyId) })
            },
            V1.MemberSuspended evt => state with
            {
                Members = Upsert(state.Members, evt.MemberId, m => m with { IsSuspended = true })
            },
            V1.MemberReinstated evt => state with
            {
                Members = Update(state.Members, evt.MemberId, m => m with { IsSuspended = false })
            },
            V1.BookReserved evt => state with
            {
                Members = Upsert(state.Members, evt.MemberId, m => m)
            },
            V1.ReservationCancelled evt => state with
            {
                Members = Upsert(state.Members, evt.MemberId, m => m)
            },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };

    static ImmutableArray<MemberView> Upsert(ImmutableArray<MemberView> list, MemberId id, Func<MemberView, MemberView> update)
    {
        var idx = -1;
        foreach (var item in list)
        {
            idx++;
            if (item.Id == id)
            {
                return list.SetItem(idx, update(item));
            }
        }
        return list.Add(update(new MemberView { Id = id }));
    }

    static ImmutableArray<MemberView> Update(ImmutableArray<MemberView> list, MemberId id, Func<MemberView, MemberView> update)
    {
        var idx = -1;
        foreach (var item in list)
        {
            idx++;
            if (item.Id == id)
            {
                return list.SetItem(idx, update(item));
            }
        }
        return list;
    }
}
