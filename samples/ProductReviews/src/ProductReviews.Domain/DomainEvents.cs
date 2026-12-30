using System.Collections.Immutable;

using Filin;

namespace ProductReviews;

public sealed record OrderLine(string ProductId, int Quantity);

public static partial class DomainEvents
{
    public static partial class V1
    {
        [EventType("OrderPlaced")]
        public sealed record OrderPlaced(string CustomerId, ImmutableArray<OrderLine> Lines)
        {
            public Tags GetTags()
            {
                var tags = new Tag[Lines.Length + 1];
                var i = 0;
                tags[i++] = $"customer:{CustomerId}";

                foreach (var line in Lines)
                {
                    tags[i++] = $"product:{line.ProductId}";
                }

                return new Tags(tags);
            }
        }

        [EventType("ProductReviewed")]
        public sealed record ProductReviewed(
            [EventTag("product")] string ProductId,
            [EventTag("customer")] string CustomerId,
            int Rating);

        [EventType("ProductDelisted")]
        public sealed record ProductDelisted([EventTag("product")] string ProductId);
    }
}
