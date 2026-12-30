using System.Collections.Immutable;

using Filin;

namespace DynamicProductPrice;

public sealed record OrderItem(string ProductId, decimal Price);

public static partial class DomainEvents
{
    public static partial class V1
    {
        [EventType("ProductDefined")]
        public sealed record ProductDefined(
            [EventTag("product")] string ProductId,
            decimal Price);

        [EventType("ProductOrdered")]
        public sealed record ProductOrdered(
            [EventTag("product")] string ProductId,
            decimal Price);

        [EventType("ProductPriceChanged")]
        public sealed record ProductPriceChanged(
            [EventTag("product")] string ProductId,
            [EventTag("priceChange")] string PriceChangeId,
            decimal NewPrice,
            decimal OldPrice,
            DateTimeOffset OldPriceValidUntil);

        [EventType("ProductsOrdered")]
        public sealed record ProductsOrdered(ImmutableArray<OrderItem> Items)
        {
            public Tags GetTags()
            {
                var tags = new Tag[Items.Length];

                for (var i = 0; i < Items.Length; i++)
                {
                    tags[i] = $"product:{Items[i].ProductId}";
                }

                return new Tags(tags);
            }
        }
    }
}
