using DynamicProductPrice.ReadModels;

using Filin;

namespace DynamicProductPrice.UseCases;

/// <summary>
/// Command to define a new product with an initial price.
/// </summary>
/// <param name="ProductId">The unique identifier of the product.</param>
/// <param name="Name">The display name of the product.</param>
/// <param name="Price">The initial price of the product.</param>
/// <param name="DefinedAt">Timestamp when the product is defined.</param>
public sealed partial record DefineProduct(
    [EventTag("product")] ProductId ProductId,
    string Name,
    Money Price,
    DateTimeOffset DefinedAt) : ICommand<ProductPriceState>;
