namespace ProductReviews.ReadModels;

/// <summary>
/// Represents the decision state used to validate whether a customer
/// has already reviewed a specific product.
/// </summary>
public sealed record ProductReviewState
{
    /// <summary>
    /// Gets a value indicating whether the customer has bought the product.
    /// </summary>
    public bool IsBoughtByCustomer { get; init; }

    /// <summary>
    /// Gets a value indicating whether a review already exists
    /// for the customer-product pair.
    /// </summary>
    public bool IsReviewedByCustomer { get; init; }

    /// <summary>
    /// Gets a value indicating whether the product has been delisted.
    /// </summary>
    public bool IsDelisted { get; init; }
}
