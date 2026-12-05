using System.Collections.Immutable;

namespace ProductReviews.ReadModels;

/// <summary>
/// Read model representing the aggregated view of all reviews for a single product.
/// </summary>
/// <remarks>
/// This view is typically produced by a query against the projection store and exposes
/// the product identifier together with the collection of reviews written for it.
/// </remarks>
public sealed record ProductReviewsView
{
    /// <summary>
    /// The reviewed product.
    /// </summary>
    public ProductId ProductId { get; init; }

    /// <summary>
    /// The reviews written for <see cref="ProductId"/>, in the order defined by the query.
    /// </summary>
    public ImmutableArray<ReviewView> Reviews { get; init; } = [];
}
