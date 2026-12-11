using Filin;

using LibraryLoans.Exceptions;
using LibraryLoans.ReadModels;

using static LibraryLoans.DomainEvents;

namespace LibraryLoans.Projectors;

[ProjectorId("ReturnCopyStateProjector")]
[QueryEventTypes(1, "CopyLent", "CopyReturned")]
[QueryTagParameters(1, "copy")]
sealed partial class ReturnCopyStateProjector : IProjector<ReturnCopyState>
{
    public static ReturnCopyState Project(DcbEventSequenced domainEvent) => Apply(new ReturnCopyState(), domainEvent);

    public static ReturnCopyState Project(ReturnCopyState state, DcbEventSequenced domainEvent) => Apply(state, domainEvent);

    static ReturnCopyState Apply(ReturnCopyState state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.CopyLent evt => state with { BorrowerId = evt.MemberId },
            V1.CopyReturned => state with { BorrowerId = null },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };
}
