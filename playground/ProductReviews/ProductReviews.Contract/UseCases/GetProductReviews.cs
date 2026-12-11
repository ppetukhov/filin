using Filin;

using ProductReviews.ReadModels;

namespace ProductReviews.UseCases;

/// <summary>
/// Represents a query to retrieve all reviews for a product.
/// </summary>
/// <param name="ProductId">The reviewed product.</param>
public sealed partial record GetProductReviews(
    [EventTag("product")] ProductId ProductId) : IQuery<ProductReviewsView>;
