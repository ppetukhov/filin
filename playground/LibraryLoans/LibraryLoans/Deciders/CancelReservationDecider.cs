using Filin;

using LibraryLoans.ReadModels;
using LibraryLoans.UseCases;

using static LibraryLoans.DomainEvents;

namespace LibraryLoans.Deciders;

[Decider]
sealed class CancelReservationDecider : IDecider<CancelReservation, ReserveBookState>
{
    public static DecideResult Decide(CancelReservation command) =>
        DomainErrors.Book.NotReservedByMember(command.BookId, command.MemberId);

    public static DecideResult Decide(CancelReservation command, ReserveBookState state) =>
        !state.ReservingMemberIds.Contains(command.MemberId)
            ? DomainErrors.Book.NotReservedByMember(command.BookId, command.MemberId)
            : new V1.ReservationCancelled(command.BookId, command.MemberId).ToDcbEvent(command);
}
