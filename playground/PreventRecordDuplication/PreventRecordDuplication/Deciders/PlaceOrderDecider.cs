using Filin;

using PreventRecordDuplication.ReadModels;
using PreventRecordDuplication.UseCases;

using static PreventRecordDuplication.DomainEvents;

namespace PreventRecordDuplication.Deciders;

/// <summary>
/// Decider handling order placement with idempotency verification rules.
/// </summary>
[Decider]
sealed class PlaceOrderDecider : IDecider<PlaceOrder, OrderPlacementState>
{
    /// <inheritdoc/>
    public static DecideResult Decide(PlaceOrder command) =>
        new V1.OrderPlaced(command.OrderId, command.IdempotencyToken, command.CustomerName).ToDcbEvent(command);

    /// <inheritdoc/>
    public static DecideResult Decide(PlaceOrder command, OrderPlacementState state) =>
        state.IsTokenUsed
            ? DomainErrors.Order.AlreadyPlaced(command.IdempotencyToken)
            : new V1.OrderPlaced(command.OrderId, command.IdempotencyToken, command.CustomerName).ToDcbEvent(command);
}
