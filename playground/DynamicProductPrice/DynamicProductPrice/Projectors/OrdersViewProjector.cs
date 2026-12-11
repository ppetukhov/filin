using DynamicProductPrice.Exceptions;
using DynamicProductPrice.ReadModels;

using Filin;

using static DynamicProductPrice.DomainEvents;

namespace DynamicProductPrice.Projectors;

[ProjectorId("OrdersViewProjector")]
[QueryEventTypes("ProductsOrdered")]
sealed partial class OrdersViewProjector : IProjector<OrdersView>
{
    public static OrdersView Project(DcbEventSequenced domainEvent) => Apply(new OrdersView(), domainEvent);

    public static OrdersView Project(DcbEventSequenced domainEvent, OrdersView state) => Apply(state, domainEvent);

    static OrdersView Apply(OrdersView state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.ProductsOrdered evt => state with
            {
                Orders = state.Orders.Add(new OrderView
                {
                    Id = evt.OrderId,
                    OrderedAt = evt.OrderedAt,
                    Items = [.. evt.Items.Select(i => new OrderedItemView(i.ProductId, i.Price, i.Quantity, i.Price * i.Quantity))],
                    TotalAmount = (Money)evt.Items.Sum(i => i.Price * i.Quantity)
                })
            },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };
}
