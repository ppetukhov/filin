using DynamicProductPrice.ReadModels;

using Filin;

namespace DynamicProductPrice.UseCases;

/// <summary>
/// Command to change the price of an existing product.
/// </summary>
/// <param name="ProductId">The unique identifier of the product.</param>
/// <param name="NewPrice">The updated price for the product.</param>
/// <param name="ChangedAt">Timestamp when the new price takes effect.</param>
public sealed partial record ChangeProductPrice(
    [EventTag("product")] ProductId ProductId,
    Money NewPrice,
    DateTimeOffset ChangedAt) : ICommand<ProductPriceState>;
