using Filin;

using static LibraryLoans.DomainEvents;

namespace LibraryLoans;

[Decider]
sealed class AddCopyToCatalogDecider : IDecider<AddCopyToCatalog, CatalogState>
{
    public static DecideResult Decide(AddCopyToCatalog command) => ToEvent(command, exists: false);

    public static DecideResult Decide(AddCopyToCatalog command, CatalogState state) =>
        ToEvent(command, state.Copies.Contains(command.CopyId));

    static DecideResult ToEvent(AddCopyToCatalog command, bool exists)
    {
        if (exists)
        {
            return DomainErrors.Copy.AlreadyInCatalog(command.CopyId);
        }

        return new V1.CopyAddedToCatalog(command.CopyId, command.BookId).ToDcbEvent([]);
    }
}

[Decider]
sealed class LendCopyDecider : IDecider<LendCopy, LendingState>
{
    public static DecideResult Decide(LendCopy command) =>
        DomainErrors.Copy.NotInCatalog(command.CopyId);

    public static DecideResult Decide(LendCopy command, LendingState state)
    {
        if (!state.CopiesInCatalog.Contains(command.CopyId))
        {
            return DomainErrors.Copy.NotInCatalog(command.CopyId);
        }

        if (state.BorrowerByCopy.ContainsKey(command.CopyId))
        {
            return DomainErrors.Copy.NotAvailable(command.CopyId);
        }

        if (state.LoanCounts.GetValueOrDefault(command.MemberId) >= 3)
        {
            return DomainErrors.Member.TooManyLoans(command.MemberId);
        }

        return new V1.CopyLent(command.CopyId, command.MemberId).ToDcbEvent(command);
    }
}

[Decider]
sealed class ReturnCopyDecider : IDecider<ReturnCopy, LendingState>
{
    public static DecideResult Decide(ReturnCopy command) =>
        DomainErrors.Copy.NotLent(command.CopyId);

    public static DecideResult Decide(ReturnCopy command, LendingState state)
    {
        if (!state.BorrowerByCopy.TryGetValue(command.CopyId, out var borrowerId))
        {
            return DomainErrors.Copy.NotLent(command.CopyId);
        }

        if (borrowerId != command.MemberId)
        {
            return DomainErrors.Copy.LentToAnotherMember(command.CopyId);
        }

        return new V1.CopyReturned(command.CopyId, command.MemberId).ToDcbEvent(command);
    }
}

[Decider]
sealed class RenewLoanDecider : IDecider<RenewLoan, RenewLoanState>
{
    public static DecideResult Decide(RenewLoan command) =>
        DomainErrors.Copy.NotLent(command.CopyId);

    public static DecideResult Decide(RenewLoan command, RenewLoanState state)
    {
        var copy = state.Copy;

        if (copy?.BorrowerId is not { } borrowerId)
        {
            return DomainErrors.Copy.NotLent(command.CopyId);
        }

        if (copy.RenewalCount >= 2)
        {
            return DomainErrors.Loan.AlreadyRenewedTwice(command.CopyId);
        }

        if (state.Member?.IsSuspended == true)
        {
            return DomainErrors.Member.Suspended(borrowerId);
        }

        if (state.Book is { ReservingMemberIds.IsEmpty: false } && copy.BookId is { } bookId)
        {
            return DomainErrors.Book.IsReserved(bookId);
        }

        return new V1.LoanRenewed(command.CopyId).ToDcbEvent(command);
    }
}

[Decider]
sealed class SuspendMemberDecider : IDecider<SuspendMember, MemberStatusState>
{
    public static DecideResult Decide(SuspendMember command) => ToEvent(command, suspended: false);

    public static DecideResult Decide(SuspendMember command, MemberStatusState state) =>
        ToEvent(command, state.IsSuspended);

    static DecideResult ToEvent(SuspendMember command, bool suspended) =>
        suspended
            ? DomainErrors.Member.AlreadySuspended(command.MemberId)
            : new V1.MemberSuspended(command.MemberId).ToDcbEvent(command);
}

[Decider]
sealed class ReinstateMemberDecider : IDecider<ReinstateMember, MemberStatusState>
{
    public static DecideResult Decide(ReinstateMember command) =>
        DomainErrors.Member.NotSuspended(command.MemberId);

    public static DecideResult Decide(ReinstateMember command, MemberStatusState state) =>
        state.IsSuspended
            ? new V1.MemberReinstated(command.MemberId).ToDcbEvent(command)
            : DomainErrors.Member.NotSuspended(command.MemberId);
}

[Decider]
sealed class ReserveBookDecider : IDecider<ReserveBook, BookReservationsState>
{
    public static DecideResult Decide(ReserveBook command) => ToEvent(command);

    public static DecideResult Decide(ReserveBook command, BookReservationsState state) =>
        state.ReservingMemberIds.Contains(command.MemberId)
            ? DomainErrors.Book.AlreadyReserved(command.BookId, command.MemberId)
            : ToEvent(command);

    static DecideResult ToEvent(ReserveBook command) =>
        new V1.BookReserved(command.BookId, command.MemberId).ToDcbEvent([]);
}

[Decider]
sealed class CancelReservationDecider : IDecider<CancelReservation, BookReservationsState>
{
    public static DecideResult Decide(CancelReservation command) =>
        DomainErrors.Book.NotReserved(command.BookId, command.MemberId);

    public static DecideResult Decide(CancelReservation command, BookReservationsState state)
    {
        if (!state.ReservingMemberIds.Contains(command.MemberId))
        {
            return DomainErrors.Book.NotReserved(command.BookId, command.MemberId);
        }

        return new V1.ReservationCancelled(command.BookId, command.MemberId).ToDcbEvent([]);
    }
}
