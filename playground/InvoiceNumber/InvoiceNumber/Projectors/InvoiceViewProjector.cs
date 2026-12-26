using Filin;

using InvoiceNumber.Exceptions;
using InvoiceNumber.ReadModels;

using static InvoiceNumber.DomainEvents;

namespace InvoiceNumber.Projectors;

[Projector("InvoiceViewProjector", InMemoryOnly = true)]
[QueryEventTypes("InvoiceCreated")]
[QueryTagParameters("invoice")]
sealed partial class InvoiceViewProjector : IProjector<InvoiceView>
{
    public static InvoiceView Project(DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.InvoiceCreated evt => new InvoiceView
            {
                Id = evt.InvoiceId,
                SeriesId = evt.SeriesId,
                Number = evt.Number,
                CustomerName = evt.CustomerName,
                Amount = evt.Amount
            },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };

    public static InvoiceView Project(DcbEventSequenced domainEvent, InvoiceView state) =>
        domainEvent.Event.Payload switch
        {
            V1.InvoiceCreated evt => state with
            {
                Id = evt.InvoiceId,
                SeriesId = evt.SeriesId,
                Number = evt.Number,
                CustomerName = evt.CustomerName,
                Amount = evt.Amount
            },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };
}
