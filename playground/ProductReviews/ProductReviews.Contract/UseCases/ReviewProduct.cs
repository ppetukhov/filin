using Filin;

using ProductReviews.ReadModels;

namespace ProductReviews.UseCases;
/// <summary>
/// Represents a command to review a product.
/// </summary>
/// <param name="ProductId">The unique identifier of the product to review.</param>
/// <param name="CustomerId">The unique identifier of the reviewing customer.</param>
/// <param name="Rating">The rating to assign, from 1 to 5.</param>
/// <param name="Comment">An optional free-form comment.</param>
public sealed partial record ReviewProduct(
    [EventTag("product")] ProductId ProductId,
    [EventTag("customer")] CustomerId CustomerId,
    int Rating,
    string? Comment
    ) : ICommand<ProductReviewState>;
