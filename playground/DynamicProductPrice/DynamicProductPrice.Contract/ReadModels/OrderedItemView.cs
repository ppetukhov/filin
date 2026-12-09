namespace DynamicProductPrice.ReadModels;

/// <summary>
/// Read model item within an order view.
/// </summary>
/// <param name="ProductId">The product identifier.</param>
/// <param name="Price">The purchase price per unit.</param>
/// <param name="Quantity">The quantity ordered.</param>
/// <param name="SubTotal">The calculated subtotal (Price * Quantity).</param>
public sealed record OrderedItemView(
    ProductId ProductId,
    Money Price,
    int Quantity,
    Money SubTotal);
