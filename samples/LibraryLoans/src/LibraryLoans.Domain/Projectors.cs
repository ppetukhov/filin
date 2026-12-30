using System.Collections.Immutable;

using Filin;

using static LibraryLoans.DomainEvents;

namespace LibraryLoans;

static class ProjectionHelpers
{
    internal static InvalidOperationException Unexpected(object? payload) =>
        new($"Unexpected event type {payload?.GetType().Name}.");
}

[Projector("CatalogStateProjector", InMemoryOnly = true)]
[QueryEventTypes("CopyAddedToCatalog")]
[QueryTagParameters("copy")]
sealed partial class CatalogStateProjector : IProjector<CatalogState>
{
    public static CatalogState Project(DcbEventSequenced domainEvent) =>
        Apply(new CatalogState(), domainEvent);

    public static CatalogState Project(DcbEventSequenced domainEvent, CatalogState state) =>
        Apply(state, domainEvent);

    static CatalogState Apply(CatalogState state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.CopyAddedToCatalog evt => state with { Copies = state.Copies.Add(evt.CopyId) },
            var evt => throw ProjectionHelpers.Unexpected(evt)
        };
}

[Projector("LendingStateProjector", InMemoryOnly = true)]
[QueryEventTypes(1, "CopyAddedToCatalog", "CopyLent", "CopyReturned")]
[QueryTagParameters(1, "copy")]
[QueryEventTypes(2, "CopyLent", "CopyReturned")]
[QueryTagParameters(2, "member")]
sealed partial class LendingStateProjector : IProjector<LendingState>
{
    public static LendingState Project(DcbEventSequenced domainEvent) =>
        Apply(new LendingState(), domainEvent);

    public static LendingState Project(DcbEventSequenced domainEvent, LendingState state) =>
        Apply(state, domainEvent);

    static LendingState Apply(LendingState state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.CopyAddedToCatalog evt => state with
            {
                CopiesInCatalog = state.CopiesInCatalog.Add(evt.CopyId)
            },
            V1.CopyLent evt => state with
            {
                BorrowerByCopy = state.BorrowerByCopy.SetItem(evt.CopyId, evt.MemberId),
                LoanCounts = Increment(state.LoanCounts, evt.MemberId)
            },
            V1.CopyReturned evt => state with
            {
                BorrowerByCopy = state.BorrowerByCopy.Remove(evt.CopyId),
                LoanCounts = Decrement(state.LoanCounts, evt.MemberId)
            },
            var evt => throw ProjectionHelpers.Unexpected(evt)
        };

    static ImmutableDictionary<string, int> Increment(ImmutableDictionary<string, int> counts, string memberId) =>
        counts.SetItem(memberId, counts.GetValueOrDefault(memberId) + 1);

    static ImmutableDictionary<string, int> Decrement(ImmutableDictionary<string, int> counts, string memberId) =>
        counts.SetItem(memberId, Math.Max(0, counts.GetValueOrDefault(memberId) - 1));
}

[Projector("CopyLoanStateProjector", InMemoryOnly = true)]
[QueryEventTypes("CopyAddedToCatalog", "CopyLent", "CopyReturned", "LoanRenewed")]
[QueryTagParameters("copy")]
sealed partial class CopyLoanStateProjector : IProjector<CopyLoanState>
{
    public static CopyLoanState Project(DcbEventSequenced domainEvent) =>
        Apply(new CopyLoanState(), domainEvent);

    public static CopyLoanState Project(DcbEventSequenced domainEvent, CopyLoanState state) =>
        Apply(state, domainEvent);

    static CopyLoanState Apply(CopyLoanState state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.CopyAddedToCatalog evt => state with { BookId = evt.BookId },
            V1.CopyLent evt => state with
            {
                BorrowerId = evt.MemberId,
                RenewalCount = 0
            },
            V1.CopyReturned => state with
            {
                BorrowerId = null,
                RenewalCount = 0
            },
            V1.LoanRenewed => state with
            {
                RenewalCount = state.RenewalCount + 1
            },
            var evt => throw ProjectionHelpers.Unexpected(evt)
        };
}

[Projector("MemberStatusStateProjector", InMemoryOnly = true)]
[QueryEventTypes("MemberSuspended", "MemberReinstated")]
[QueryTagParameters("member")]
sealed partial class MemberStatusStateProjector : IProjector<MemberStatusState>
{
    public static MemberStatusState Project(DcbEventSequenced domainEvent) =>
        Apply(new MemberStatusState(), domainEvent);

    public static MemberStatusState Project(DcbEventSequenced domainEvent, MemberStatusState state) =>
        Apply(state, domainEvent);

    static MemberStatusState Apply(MemberStatusState state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.MemberSuspended => state with { IsSuspended = true },
            V1.MemberReinstated => state with { IsSuspended = false },
            var evt => throw ProjectionHelpers.Unexpected(evt)
        };
}

[Projector("BookReservationsStateProjector", InMemoryOnly = true)]
[QueryEventTypes("BookReserved", "ReservationCancelled")]
[QueryTagParameters("book")]
sealed partial class BookReservationsStateProjector : IProjector<BookReservationsState>
{
    public static BookReservationsState Project(DcbEventSequenced domainEvent) =>
        Apply(new BookReservationsState(), domainEvent);

    public static BookReservationsState Project(DcbEventSequenced domainEvent, BookReservationsState state) =>
        Apply(state, domainEvent);

    static BookReservationsState Apply(BookReservationsState state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.BookReserved evt => state with
            {
                ReservingMemberIds = state.ReservingMemberIds.Add(evt.MemberId)
            },
            V1.ReservationCancelled evt => state with
            {
                ReservingMemberIds = state.ReservingMemberIds.Remove(evt.MemberId)
            },
            var evt => throw ProjectionHelpers.Unexpected(evt)
        };
}

[ChainedProjector("RenewLoanStateProjector")]
[ChainStage(1, typeof(CopyLoanStateProjector), nameof(RenewLoanState.Copy))]
[ChainStageTag(1, "copy")]
[ChainStage(2, typeof(MemberStatusStateProjector), nameof(RenewLoanState.Member))]
[ChainStageTag(2, "member", FromStage = 1, FromState = nameof(CopyLoanState.BorrowerId))]
[ChainStage(3, typeof(BookReservationsStateProjector), nameof(RenewLoanState.Book))]
[ChainStageTag(3, "book", FromStage = 1, FromState = nameof(CopyLoanState.BookId))]
sealed partial class RenewLoanStateProjector : IChainedProjector<RenewLoanState>;
