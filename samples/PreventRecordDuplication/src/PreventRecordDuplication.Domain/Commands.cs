using Filin;

namespace PreventRecordDuplication;

public sealed partial record PlaceOrder(
    string OrderId,
    [EventTag("idempotencyToken")] string IdempotencyToken) : ICommand<OrderPlacementState>;
