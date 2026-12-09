using System.Collections.Immutable;

using Filin;

namespace DynamicProductPrice;

/// <summary>
/// Container class defining domain events emitted by the Dynamic Product Price domain.
/// </summary>
static partial class DomainEvents
{
    /// <summary>
    /// Version 1 domain event definitions.
    /// </summary>
    public static partial class V1
    {
        /// <summary>
        /// Domain event emitted when a new product is defined with its initial price.
        /// </summary>
        /// <param name="ProductId">The unique identifier of the product.</param>
        /// <param name="Name">The display name of the product.</param>
        /// <param name="Price">The initial price of the product.</param>
        /// <param name="At">Timestamp when the price was set.</param>
        [EventType("ProductDefined")]
        public sealed record ProductDefined(
            [EventTag("product")] ProductId ProductId,
            string Name,
            Money Price,
            DateTimeOffset At);

        /// <summary>
        /// Domain event emitted when a product price is updated.
        /// </summary>
        /// <param name="ProductId">The unique identifier of the product.</param>
        /// <param name="NewPrice">The updated price of the product.</param>
        /// <param name="At">Timestamp when the new price took effect.</param>
        [EventType("ProductPriceChanged")]
        public sealed record ProductPriceChanged(
            [EventTag("product")] ProductId ProductId,
            Money NewPrice,
            DateTimeOffset At);

        /// <summary>
        /// Domain event emitted when an order containing one or more products is successfully placed.
        /// </summary>
        /// <param name="OrderId">The unique identifier of the placed order.</param>
        /// <param name="Items">The items included in the order with their verified prices.</param>
        /// <param name="OrderedAt">Timestamp when the order was placed.</param>
        [EventType("ProductsOrdered")]
        public sealed record ProductsOrdered(
            [EventTag("order")] OrderId OrderId,
            ImmutableArray<OrderedItem> Items,
            DateTimeOffset OrderedAt);
    }

    /// <summary>
    /// Represents an ordered product item within a <see cref="V1.ProductsOrdered"/> event payload.
    /// </summary>
    /// <param name="ProductId">The product identifier.</param>
    /// <param name="Price">The verified purchase price of the product.</param>
    /// <param name="Quantity">The quantity ordered.</param>
    public sealed record OrderedItem(
        ProductId ProductId,
        Money Price,
        int Quantity);
}
