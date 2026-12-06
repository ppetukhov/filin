using Filin;

using LibraryLoans.ReadModels;
using LibraryLoans.UseCases;

using static LibraryLoans.DomainEvents;

namespace LibraryLoans.Deciders;

[Decider]
sealed class ReserveBookDecider : IDecider<ReserveBook, ReserveBookState>
{
    public static DecideResult Decide(ReserveBook command) =>
        new V1.BookReserved(command.BookId, command.MemberId).ToDcbEvent(command);

    public static DecideResult Decide(ReserveBook command, ReserveBookState state)
    {
        return state.ReservingMemberIds.Contains(command.MemberId)
            ? DomainErrors.Book.AlreadyReservedByMember(command.BookId, command.MemberId)
            : (DecideResult)new V1.BookReserved(command.BookId, command.MemberId).ToDcbEvent(command);
    }
}
