using DynamicProductPrice.ReadModels;

using Filin;

namespace DynamicProductPrice.UseCases;

/// <summary>
/// Query to retrieve all products in the catalog.
/// </summary>
public sealed record GetAllProducts : IQuery<ProductsView>
{
    /// <inheritdoc/>
    public Tags GetTags() => [];
}
