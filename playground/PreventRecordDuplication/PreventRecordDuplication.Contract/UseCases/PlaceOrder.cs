using Filin;

using PreventRecordDuplication.ReadModels;

namespace PreventRecordDuplication.UseCases;

/// <summary>
/// Command to place an order with an assigned idempotency token.
/// </summary>
/// <param name="OrderId">The unique identifier of the order.</param>
/// <param name="IdempotencyToken">The idempotency token to prevent duplicate submissions.</param>
/// <param name="CustomerName">The name of the customer placing the order.</param>
public sealed partial record PlaceOrder(
    [EventTag("orderId")] OrderId OrderId,
    [EventTag("idempotencyToken")] IdempotencyToken IdempotencyToken,
    string CustomerName) : ICommand<OrderPlacementState>;
