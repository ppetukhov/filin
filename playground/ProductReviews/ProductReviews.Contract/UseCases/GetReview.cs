using Filin;

using ProductReviews.ReadModels;

namespace ProductReviews.UseCases;

/// <summary>
/// Represents a query to retrieve a single review by product and customer.
/// </summary>
/// <param name="ProductId">The reviewed product.</param>
/// <param name="CustomerId">The customer who wrote the review.</param>
public sealed partial record GetReview(
    [EventTag("product")] ProductId ProductId,
    [EventTag("customer")] CustomerId CustomerId) : IQuery<ReviewView>;
