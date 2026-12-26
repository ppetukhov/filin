using DynamicProductPrice.Exceptions;
using DynamicProductPrice.ReadModels;

using Filin;

using static DynamicProductPrice.DomainEvents;

namespace DynamicProductPrice.Projectors;

[Projector("DynOrderViewProjector", InMemoryOnly = true)]
[QueryEventTypes("ProductsOrdered")]
[QueryTagParameters("order")]
sealed partial class OrderViewProjector : IProjector<OrderView>
{
    public static OrderView Project(DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.ProductsOrdered evt => new OrderView
            {
                Id = evt.OrderId,
                OrderedAt = evt.OrderedAt,
                Items = [.. evt.Items.Select(i => new OrderedItemView(i.ProductId, i.Price, i.Quantity, i.Price * i.Quantity))],
                TotalAmount = (Money)evt.Items.Sum(i => i.Price * i.Quantity)
            },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };

    public static OrderView Project(DcbEventSequenced domainEvent, OrderView state) =>
        domainEvent.Event.Payload switch
        {
            V1.ProductsOrdered evt => state with
            {
                Id = evt.OrderId,
                OrderedAt = evt.OrderedAt,
                Items = [.. evt.Items.Select(i => new OrderedItemView(i.ProductId, i.Price, i.Quantity, i.Price * i.Quantity))],
                TotalAmount = (Money)evt.Items.Sum(i => i.Price * i.Quantity)
            },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };
}
