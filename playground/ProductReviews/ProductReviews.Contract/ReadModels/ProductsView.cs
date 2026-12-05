using System.Collections.Immutable;

namespace ProductReviews.ReadModels;

/// <summary>
/// Represents a view model of a collection of products.
/// </summary>
public sealed record ProductsView
{
    /// <summary>
    /// Gets the products in the collection.
    /// </summary>
    public ImmutableArray<ProductView> Products { get; init; } = [];
}
