using System.Collections.Immutable;

using Filin;

using LibraryLoans.Exceptions;
using LibraryLoans.ReadModels;

using static LibraryLoans.DomainEvents;

namespace LibraryLoans.Projectors;

[ProjectorId("LendCopyStateProjector")]
[QueryEventTypes(1, "CopyAddedToCatalog", "CopyLent", "CopyReturned")]
[QueryTagParameters(1, "copy")]
[QueryEventTypes(2, "CopyLent", "CopyReturned", "MemberSuspended", "MemberReinstated")]
[QueryTagParameters(2, "member")]
sealed partial class LendCopyStateProjector : IProjector<LendCopyState>
{
    public static LendCopyState Project(DcbEventSequenced domainEvent) => Apply(new LendCopyState(), domainEvent);

    public static LendCopyState Project(DcbEventSequenced domainEvent, LendCopyState state) => Apply(state, domainEvent);

    static LendCopyState Apply(LendCopyState state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.CopyAddedToCatalog evt => state with { Exists = true, TargetCopyId = evt.CopyId },
            V1.CopyLent evt => ApplyCopyLent(state, evt),
            V1.CopyReturned evt => ApplyCopyReturned(state, evt),
            V1.MemberSuspended => state with { IsBorrowerSuspended = true },
            V1.MemberReinstated => state with { IsBorrowerSuspended = false },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };

    static LendCopyState ApplyCopyLent(LendCopyState state, V1.CopyLent evt)
    {
        var isTargetCopy = state.TargetCopyId == evt.CopyId;
        return state with
        {
            Exists = true,
            IsLent = isTargetCopy || state.IsLent,
            DueDate = isTargetCopy ? evt.DueDate : state.DueDate,
            MemberActiveLoansCount = Upsert(state.MemberActiveLoansCount, evt.MemberId, cnt => cnt + 1)
        };
    }

    static LendCopyState ApplyCopyReturned(LendCopyState state, V1.CopyReturned evt)
    {
        var isTargetCopy = state.TargetCopyId == evt.CopyId;
        return state with
        {
            IsLent = !isTargetCopy && state.IsLent,
            DueDate = isTargetCopy ? null : state.DueDate,
            MemberActiveLoansCount = Upsert(state.MemberActiveLoansCount, evt.MemberId, cnt => Math.Max(0, cnt - 1))
        };
    }

    static ImmutableDictionary<MemberId, int> Upsert(ImmutableDictionary<MemberId, int> dict, MemberId id, Func<int, int> update) =>
        dict.TryGetValue(id, out var value) ? dict.SetItem(id, update(value)) : dict.Add(id, update(0));
}
