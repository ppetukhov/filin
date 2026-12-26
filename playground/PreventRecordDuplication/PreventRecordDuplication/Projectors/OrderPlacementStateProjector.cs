using Filin;

using PreventRecordDuplication.Exceptions;
using PreventRecordDuplication.ReadModels;

using static PreventRecordDuplication.DomainEvents;

namespace PreventRecordDuplication.Projectors;

/// <summary>
/// Projector that accumulates decision state to evaluate idempotency token constraints.
/// Enforces FailFast principle on unhandled event payloads.
/// </summary>
[Projector("OrderPlacementStateProjector", InMemoryOnly = true)]
[QueryEventTypes("pOrderPlaced")]
[QueryTagParameters("idempotencyToken")]
sealed partial class OrderPlacementStateProjector : IProjector<OrderPlacementState>
{
    /// <inheritdoc/>
    public static OrderPlacementState Project(DcbEventSequenced domainEvent) => Apply(new OrderPlacementState(), domainEvent);

    /// <inheritdoc/>
    public static OrderPlacementState Project(DcbEventSequenced domainEvent, OrderPlacementState state) => Apply(state, domainEvent);

    static OrderPlacementState Apply(OrderPlacementState state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.OrderPlaced => state with
            {
                IsTokenUsed = true
            },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };
}
