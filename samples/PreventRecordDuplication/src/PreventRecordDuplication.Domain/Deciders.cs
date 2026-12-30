using Filin;

using static PreventRecordDuplication.DomainEvents;

namespace PreventRecordDuplication;

[Decider]
sealed class PlaceOrderDecider : IDecider<PlaceOrder, OrderPlacementState>
{
    public static DecideResult Decide(PlaceOrder command) => ToEvent(command);

    public static DecideResult Decide(PlaceOrder command, OrderPlacementState state) =>
        state.UsedTokens.Contains(command.IdempotencyToken)
            ? DomainErrors.AlreadyPlaced(command.IdempotencyToken)
            : ToEvent(command);

    static DecideResult ToEvent(PlaceOrder command) =>
        new V1.OrderPlaced(command.OrderId, command.IdempotencyToken).ToDcbEvent([]);
}
