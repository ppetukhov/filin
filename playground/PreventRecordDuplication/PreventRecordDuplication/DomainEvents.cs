using Filin;

namespace PreventRecordDuplication;

/// <summary>
/// Domain events for the Prevent Record Duplication domain.
/// </summary>
static partial class DomainEvents
{
    public static partial class V1
    {
        /// <summary>
        /// Domain event emitted when an order is placed using an order identifier and idempotency token.
        /// </summary>
        /// <param name="OrderId">The identifier of the placed order.</param>
        /// <param name="IdempotencyToken">The idempotency token associated with the request.</param>
        /// <param name="CustomerName">The name of the customer placing the order.</param>
        [EventType("pOrderPlaced")]
        public sealed record OrderPlaced(
            [EventTag("orderId")] OrderId OrderId,
            [EventTag("idempotencyToken")] IdempotencyToken IdempotencyToken,
            string CustomerName);
    }
}
