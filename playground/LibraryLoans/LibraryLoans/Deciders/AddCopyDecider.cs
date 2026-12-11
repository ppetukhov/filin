using Filin;

using LibraryLoans.ReadModels;
using LibraryLoans.UseCases;

using static LibraryLoans.DomainEvents;

namespace LibraryLoans.Deciders;

[Decider]
sealed class AddCopyDecider : IDecider<AddCopyToCatalog, AddCopyState>
{
    public static DecideResult Decide(UseCases.AddCopyToCatalog command) =>
       new V1.CopyAddedToCatalog(command.CopyId, command.BookId).ToDcbEvent(command);

    public static DecideResult Decide(AddCopyToCatalog command, AddCopyState state)
    {
        return state.Exists
            ? DomainErrors.Copy.AlreadyExists(command.CopyId)
            : new V1.CopyAddedToCatalog(command.CopyId, command.BookId).ToDcbEvent(command);
    }
}
