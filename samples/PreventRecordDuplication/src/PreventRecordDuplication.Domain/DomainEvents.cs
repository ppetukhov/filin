using Filin;

namespace PreventRecordDuplication;

public static partial class DomainEvents
{
    public static partial class V1
    {
        // The "p" prefix keeps the event type distinct from ProductReviews.OrderPlaced
        // when multiple samples are compiled in the same solution.
        [EventType("pOrderPlaced")]
        public sealed record OrderPlaced(
            [EventTag("orderId")] string OrderId,
            [EventTag("idempotencyToken")] string IdempotencyToken);
    }
}
