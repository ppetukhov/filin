using Filin;

namespace ProductReviews;

static class DomainErrors
{
    internal static class Product
    {
        internal static DecideResult Delisted(string productId) =>
            ("PRODUCT_DELISTED", $"Product '{productId}' was delisted.");
    }

    internal static class Review
    {
        internal static DecideResult NotVerifiedPurchase(string customerId, string productId) =>
            ("UNVERIFIED_PURCHASE", $"Only customers who bought product '{productId}' can review it.");

        internal static DecideResult AlreadyReviewed(string customerId, string productId) =>
            ("PRODUCT_ALREADY_REVIEWED", $"Customer '{customerId}' already reviewed product '{productId}'.");

        internal static DecideResult InvalidRating(int rating) =>
            ("INVALID_RATING", $"Rating '{rating}' must be between 1 and 5.");
    }

    internal static class Order
    {
        internal static DecideResult EmptyLines() =>
            ("EMPTY_ORDER", "Order is empty.");
    }
}
