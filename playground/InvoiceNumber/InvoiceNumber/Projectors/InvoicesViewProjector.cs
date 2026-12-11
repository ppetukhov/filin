using System.Collections.Immutable;

using Filin;

using InvoiceNumber.Exceptions;
using InvoiceNumber.ReadModels;

using static InvoiceNumber.DomainEvents;

namespace InvoiceNumber.Projectors;

[ProjectorId("InvoicesViewProjector")]
[QueryEventTypes(1, "InvoiceCreated")]
sealed partial class InvoicesViewProjector : IProjector<InvoicesView>
{
    public static InvoicesView Project(DcbEventSequenced domainEvent) =>
        Apply(new(), domainEvent);

    public static InvoicesView Project(DcbEventSequenced domainEvent, InvoicesView state) =>
        Apply(state, domainEvent);

    static InvoicesView Apply(InvoicesView state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.InvoiceCreated evt => state with
            {
                Invoices = Upsert(state.Invoices, evt.InvoiceId, i => i with
                {
                    SeriesId = evt.SeriesId,
                    Number = evt.Number,
                    CustomerName = evt.CustomerName,
                    Amount = evt.Amount
                })
            },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };

    static ImmutableArray<InvoiceView> Upsert(
        ImmutableArray<InvoiceView> list,
        InvoiceId id,
        Func<InvoiceView, InvoiceView> update)
    {
        var idx = -1;
        foreach (var item in list)
        {
            idx++;
            if (item.Id == id)
            {
                return list.SetItem(idx, update(item));
            }
        }
        return list.Add(update(new InvoiceView { Id = id }));
    }
}
