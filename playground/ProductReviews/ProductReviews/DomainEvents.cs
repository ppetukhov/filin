using System.Collections.Immutable;

using Filin;

namespace ProductReviews;

static partial class DomainEvents
{
    internal static partial class V1
    {
        [EventType("OrderPlaced")]
        public sealed record OrderPlaced(
            CustomerId CustomerId,
            ImmutableArray<OrderLine> Lines)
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
            [EventTag("product")] ProductId ProductId,
            [EventTag("customer")] CustomerId CustomerId,
            int Rating,
            string? Comment);

        [EventType("ProductDelisted")]
        public sealed record ProductDelisted(
            [EventTag("product")] ProductId ProductId);

        [EventType("ProductListed")]
        public sealed record ProductListed(
            [EventTag("product")] ProductId ProductId);
    }

    public sealed record OrderLine(ProductId ProductId, int Quantity);
}
