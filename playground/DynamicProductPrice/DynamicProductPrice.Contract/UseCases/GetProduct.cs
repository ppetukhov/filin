using DynamicProductPrice.ReadModels;

using Filin;

namespace DynamicProductPrice.UseCases;

/// <summary>
/// Query to retrieve details for a specific product.
/// </summary>
/// <param name="ProductId">The unique identifier of the target product.</param>
public sealed partial record GetProduct(
    [EventTag("product")] ProductId ProductId) : IQuery<ProductView>;
