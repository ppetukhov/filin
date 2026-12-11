using System.Collections.Immutable;

namespace ProductReviews.ReadModels;

/// <summary>
/// Projected state for the <see cref="UseCases.PlaceOrder"/> flow, tracking whether the
/// customer in scope has bought the product in scope.
/// </summary>
public sealed record PlaceOrderState
{
    /// <summary>
    /// Gets the set of delisted product identifiers observed for the products in scope.
    /// </summary>
    public ImmutableHashSet<ProductId> Delisted { get; init; } = [];
}
