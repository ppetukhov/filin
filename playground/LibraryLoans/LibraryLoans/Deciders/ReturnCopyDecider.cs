using Filin;

using LibraryLoans.ReadModels;

using static LibraryLoans.DomainEvents;

namespace LibraryLoans.Deciders;

[Decider]
sealed class ReturnCopyDecider : IDecider<ReturnCopy, ReturnCopyState>
{
    public static DecideResult Decide(ReturnCopy command) =>
        DomainErrors.Copy.NotLent(command.CopyId);

    public static DecideResult Decide(ReturnCopy command, ReturnCopyState state)
    {
        if (state.BorrowerId is null)
        {
            return DomainErrors.Copy.NotLent(command.CopyId);
        }

        if (state.BorrowerId != command.MemberId)
        {
            return DomainErrors.Copy.BorrowerMismatch(command.CopyId, command.MemberId);
        }

        return new V1.CopyReturned(command.CopyId, command.MemberId).ToDcbEvent(command);
    }
}
