using Filin;

namespace PreventRecordDuplication;

/// <summary>
/// Centralized factory for declaring strongly-typed business rule domain errors.
/// </summary>
public static class DomainErrors
{
    /// <summary>
    /// Domain errors related to order placement and idempotency verification.
    /// </summary>
    internal static class Order
    {
        /// <summary>
        /// Creates a domain error indicating that an order was already placed with this idempotency token.
        /// </summary>
        /// <param name="idempotencyToken">The duplicated idempotency token.</param>
        /// <returns>A <see cref="DecideResult"/> containing the error details.</returns>
        public static DecideResult AlreadyPlaced(IdempotencyToken idempotencyToken) =>
            ("IDEMPOTENCY_TOKEN_ALREADY_USED", $"Order was already placed with idempotency token '{idempotencyToken}'.");
    }
}
