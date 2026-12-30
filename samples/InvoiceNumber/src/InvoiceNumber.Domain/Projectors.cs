using Filin;

using static InvoiceNumber.DomainEvents;

namespace InvoiceNumber;

[Projector("NextInvoiceNumberProjector", InMemoryOnly = true)]
[QueryEventTypes("InvoiceCreated")]
sealed partial class NextInvoiceNumberProjector : IProjector<CreateInvoiceState>
{
    public static CreateInvoiceState Project(DcbEventSequenced domainEvent) =>
        Apply(new CreateInvoiceState(), domainEvent);

    public static CreateInvoiceState Project(DcbEventSequenced domainEvent, CreateInvoiceState state) =>
        Apply(state, domainEvent);

    static CreateInvoiceState Apply(CreateInvoiceState state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.InvoiceCreated evt => state with { NextNumber = evt.InvoiceNumber + 1 },
            var evt => throw new InvalidOperationException($"Unexpected event type {evt?.GetType().Name}.")
        };
}
