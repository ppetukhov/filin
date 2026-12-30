using Filin;

namespace DynamicProductPrice;

static class DomainErrors
{
    internal static class Product
    {
        internal static DecideResult AlreadyDefined(string productId) =>
            ("PRODUCT_ALREADY_DEFINED", $"Product '{productId}' already exists.");

        internal static DecideResult NotFound(string productId) =>
            ("PRODUCT_NOT_FOUND", $"Product '{productId}' does not exist.");

        internal static DecideResult PriceNoLongerValid(string productId) =>
            ("PRICE_NO_LONGER_VALID", $"The displayed price for product '{productId}' is no longer valid.");

        internal static DecideResult CartEmpty() =>
            ("CART_EMPTY", "Cart is empty.");
    }
}
