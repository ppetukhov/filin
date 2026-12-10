using Filin;

using PreventRecordDuplication.Exceptions;
using PreventRecordDuplication.ReadModels;

using static PreventRecordDuplication.DomainEvents;

namespace PreventRecordDuplication.Projectors;

/// <summary>
/// Projector that builds read views for individual placed orders.
/// </summary>
[ProjectorId("PreventDupOrderViewProjector")]
[QueryEventTypes("pOrderPlaced")]
[QueryTagParameters("orderId")]
sealed partial class OrderViewProjector : IProjector<OrderView>
{
    /// <inheritdoc/>
    public static OrderView Project(DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.OrderPlaced evt => new OrderView
            {
                OrderId = evt.OrderId,
                IdempotencyToken = evt.IdempotencyToken,
                CustomerName = evt.CustomerName
            },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };

    /// <inheritdoc/>
    public static OrderView Project(OrderView state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.OrderPlaced evt => state with
            {
                OrderId = evt.OrderId,
                IdempotencyToken = evt.IdempotencyToken,
                CustomerName = evt.CustomerName
            },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };
}
