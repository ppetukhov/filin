using Filin;

using PreventRecordDuplication.Exceptions;
using PreventRecordDuplication.ReadModels;

using static PreventRecordDuplication.DomainEvents;

namespace PreventRecordDuplication.Projectors;

/// <summary>
/// Projector that builds the collection view of all placed orders in the system.
/// </summary>
[ProjectorId("PreventDupOrdersViewProjector")]
[QueryEventTypes("pOrderPlaced")]
sealed partial class OrdersViewProjector : IProjector<OrdersView>
{
    /// <inheritdoc/>
    public static OrdersView Project(DcbEventSequenced domainEvent) => Apply(new OrdersView(), domainEvent);

    /// <inheritdoc/>
    public static OrdersView Project(OrdersView state, DcbEventSequenced domainEvent) => Apply(state, domainEvent);

    static OrdersView Apply(OrdersView state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.OrderPlaced evt => state with
            {
                Orders = state.Orders.Add(new OrderView
                {
                    OrderId = evt.OrderId,
                    IdempotencyToken = evt.IdempotencyToken,
                    CustomerName = evt.CustomerName
                })
            },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };
}
