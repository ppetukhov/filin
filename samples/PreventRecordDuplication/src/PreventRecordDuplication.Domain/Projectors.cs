using Filin;

using static PreventRecordDuplication.DomainEvents;

namespace PreventRecordDuplication;

[Projector("OrderPlacementStateProjector", InMemoryOnly = true)]
[QueryEventTypes("pOrderPlaced")]
[QueryTagParameters("idempotencyToken")]
sealed partial class OrderPlacementStateProjector : IProjector<OrderPlacementState>
{
    public static OrderPlacementState Project(DcbEventSequenced domainEvent) =>
        Apply(new OrderPlacementState(), domainEvent);

    public static OrderPlacementState Project(DcbEventSequenced domainEvent, OrderPlacementState state) =>
        Apply(state, domainEvent);

    static OrderPlacementState Apply(OrderPlacementState state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.OrderPlaced evt => state with
            {
                UsedTokens = state.UsedTokens.Add(evt.IdempotencyToken)
            },
            var evt => throw new InvalidOperationException($"Unexpected event type {evt?.GetType().Name}.")
        };
}
