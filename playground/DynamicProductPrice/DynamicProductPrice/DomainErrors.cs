using Filin;

namespace DynamicProductPrice;

/// <summary>
/// Centralized factory for all domain and business errors.
/// </summary>
public static class DomainErrors
{
    /// <summary>
    /// Domain errors related to product creation and dynamic price verification.
    /// </summary>
    internal static class Product
    {
        /// <summary>
        /// Creates a domain error indicating that a product with the specified identifier already exists.
        /// </summary>
        /// <param name="productId">The identifier of the existing product.</param>
        /// <returns>A <see cref="DecideResult"/> containing the error details.</returns>
        public static DecideResult AlreadyDefined(ProductId productId) =>
            ("PRODUCT_ALREADY_DEFINED", $"Product '{productId}' is already defined.");

        /// <summary>
        /// Creates a domain error indicating that a product with the specified identifier was not found.
        /// </summary>
        /// <param name="productId">The identifier of the missing product.</param>
        /// <returns>A <see cref="DecideResult"/> containing the error details.</returns>
        public static DecideResult NotFound(ProductId productId) =>
            ("PRODUCT_NOT_FOUND", $"Product '{productId}' was not found.");

        /// <summary>
        /// Creates a domain error indicating that a product price is invalid (must be greater than zero).
        /// </summary>
        /// <param name="price">The invalid price amount.</param>
        /// <returns>A <see cref="DecideResult"/> containing the error details.</returns>
        public static DecideResult InvalidPrice(Money price) =>
            ("INVALID_PRODUCT_PRICE", $"Product price '{price}' must be greater than zero.");

        /// <summary>
        /// Creates a domain error indicating that the displayed price for a product is no longer valid or its grace period has expired.
        /// </summary>
        /// <param name="productId">The identifier of the product.</param>
        /// <param name="displayedPrice">The displayed price submitted by the customer.</param>
        /// <returns>A <see cref="DecideResult"/> containing the error details.</returns>
        public static DecideResult PriceNoLongerValid(ProductId productId, Money displayedPrice) =>
            ("PRICE_NO_LONGER_VALID", $"The displayed price '{displayedPrice}' for product '{productId}' is no longer valid or grace period expired.");

        /// <summary>
        /// Creates a domain error indicating that the ordered quantity must be greater than zero.
        /// </summary>
        /// <param name="productId">The identifier of the product.</param>
        /// <returns>A <see cref="DecideResult"/> containing the error details.</returns>
        public static DecideResult InvalidQuantity(ProductId productId) =>
            ("INVALID_ORDER_QUANTITY", $"Ordered quantity for product '{productId}' must be greater than zero.");
    }
}
