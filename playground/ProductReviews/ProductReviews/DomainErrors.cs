using Filin;

namespace ProductReviews;

/// <summary>
/// Centralized factory for all domain and business errors.
/// </summary>
public static class DomainErrors
{
    internal static class Product
    {
        internal static DecideResult Delisted(ProductId productId) =>
            ("PRODUCT_DELISTED", $"Product '{productId}' has been delisted and cannot be modified or reviewed.");

        internal static DecideResult AlreadyDelisted(ProductId productId) =>
            ("PRODUCT_ALREADY_DELISTED", $"Product '{productId}' is already delisted.");
    }

    internal static class Review
    {
        internal static DecideResult NotVerifiedPurchase(CustomerId customerId, ProductId productId) =>
            ("UNVERIFIED_PURCHASE", $"Customer '{customerId}' can only review product '{productId}' after purchasing it.");

        internal static DecideResult AlreadyReviewed(CustomerId customerId, ProductId productId) =>
            ("PRODUCT_ALREADY_REVIEWED", $"Customer '{customerId}' has already submitted a review for product '{productId}'.");

        internal static DecideResult InvalidRating(int rating) =>
            ("INVALID_RATING", $"Rating '{rating}' must be between 1 and 5.");
    }

    internal static class Order
    {
        internal static DecideResult EmptyLines() =>
            ("EMPTY_ORDER", "An order must contain at least one product line.");
    }
}
