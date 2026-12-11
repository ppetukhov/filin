using System.Collections.Immutable;

namespace DynamicProductPrice.ReadModels;

/// <summary>
/// Read model representing all products in the catalog.
/// </summary>
public sealed record ProductsView
{
    /// <summary>Gets the collection of product views.</summary>
    public ImmutableArray<ProductView> Products { get; init; } = [];
}
