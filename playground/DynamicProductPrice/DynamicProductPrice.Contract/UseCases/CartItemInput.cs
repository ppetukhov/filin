namespace DynamicProductPrice.UseCases;

/// <summary>
/// Input model for an item in an order request.
/// </summary>
/// <param name="ProductId">The unique identifier of the product.</param>
/// <param name="DisplayedPrice">The price displayed to the customer at checkout.</param>
/// <param name="Quantity">The quantity of items being purchased.</param>
public sealed record CartItemInput(
    ProductId ProductId,
    Money DisplayedPrice,
    int Quantity);
