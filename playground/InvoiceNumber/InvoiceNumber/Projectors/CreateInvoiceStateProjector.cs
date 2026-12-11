using Filin;

using InvoiceNumber.Exceptions;
using InvoiceNumber.ReadModels;

using static InvoiceNumber.DomainEvents;

namespace InvoiceNumber;

/// <summary>
/// Projector maintaining state for allocating monotonic sequence numbers.
/// </summary>
[ProjectorId("CreateInvoiceStateProjector")]
[QueryEventTypes(1, "InvoiceCreated")]
[QueryTagParameters(1, "invoice")]
[QueryEventTypes(2, "InvoiceCreated")]
[QueryTagParameters(2, "series")]
sealed partial class CreateInvoiceStateProjector : IProjector<CreateInvoiceState>
{
    public static CreateInvoiceState Project(DcbEventSequenced domainEvent) =>
        Apply(new(), domainEvent);

    public static CreateInvoiceState Project(CreateInvoiceState state, DcbEventSequenced domainEvent) =>
        Apply(state, domainEvent);

    static CreateInvoiceState Apply(CreateInvoiceState state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.InvoiceCreated evt => state with
            {
                ExistingInvoiceIds = state.ExistingInvoiceIds.Add(evt.InvoiceId),
                CurrentMaxNumber = Math.Max(state.CurrentMaxNumber, evt.Number)
            },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };
}
