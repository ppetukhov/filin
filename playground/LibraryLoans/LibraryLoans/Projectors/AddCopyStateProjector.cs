using Filin;

using LibraryLoans.Exceptions;
using LibraryLoans.ReadModels;

using static LibraryLoans.DomainEvents;

namespace LibraryLoans.Projectors;

[Projector("AddCopyStateProjector", InMemoryOnly = true)]
[QueryEventTypes(1, "CopyAddedToCatalog")]
[QueryTagParameters(1, "copy")]
sealed partial class AddCopyStateProjector : IProjector<AddCopyState>
{
    public static AddCopyState Project(DcbEventSequenced domainEvent) => Apply(new AddCopyState(), domainEvent);

    public static AddCopyState Project(DcbEventSequenced domainEvent, AddCopyState state) => Apply(state, domainEvent);

    static AddCopyState Apply(AddCopyState state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.CopyAddedToCatalog => state with { Exists = true },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };
}
