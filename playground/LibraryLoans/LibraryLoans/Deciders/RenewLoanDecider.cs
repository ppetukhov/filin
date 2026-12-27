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
        var copy = state.Copy;

        if (copy?.BorrowerId is not { } borrowerId)
        {
            return DomainErrors.Copy.NotLent(command.CopyId);
        }

        if (copy.RenewalCount >= MaxRenewals)
        {
            return DomainErrors.Loan.AlreadyRenewedTwice(command.CopyId);
        }

        if (state.Member?.IsSuspended == true)
        {
            return DomainErrors.Member.IsSuspended(borrowerId);
        }

        if (state.Book is { ReservingMemberIds.IsEmpty: false } && copy.BookId is { } bookId)
        {
            return DomainErrors.Book.IsReserved(bookId);
        }

        var baseDate = copy.DueDate ?? DateOnly.FromDateTime(command.Now.UtcDateTime);
        var newDueDate = baseDate.AddDays(command.Days);

        return new V1.LoanRenewed(command.CopyId, newDueDate).ToDcbEvent(command);
    }
}
