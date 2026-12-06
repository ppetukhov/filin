using Filin;

using LibraryLoans.ReadModels;
using LibraryLoans.UseCases;

using static LibraryLoans.DomainEvents;

namespace LibraryLoans.Deciders;

[Decider]
sealed class RenewLoanDecider : IDecider<RenewLoan, RenewLoanState>
{
    /// <summary>
    /// Maximum allowed renewals per loan period.
    /// </summary>
    public const int MaxRenewals = 2;

    public static DecideResult Decide(RenewLoan command) =>
        DomainErrors.Copy.NotLent(command.CopyId);

    public static DecideResult Decide(RenewLoan command, RenewLoanState state)
    {
        if (state.BorrowerId is null)
        {
            return DomainErrors.Copy.NotLent(command.CopyId);
        }

        if (state.RenewalCount >= MaxRenewals)
        {
            return DomainErrors.Loan.AlreadyRenewedTwice(command.CopyId);
        }

        if (state.IsBorrowerSuspended)
        {
            return DomainErrors.Member.IsSuspended(state.BorrowerId.Value);
        }

        if (state.HasBookReservations && state.BookId is not null)
        {
            return DomainErrors.Book.IsReserved(state.BookId.Value);
        }

        var baseDate = state.DueDate ?? DateOnly.FromDateTime(command.Now.UtcDateTime);
        var newDueDate = baseDate.AddDays(command.Days);

        return new V1.LoanRenewed(command.CopyId, newDueDate).ToDcbEvent(command);
    }
}
