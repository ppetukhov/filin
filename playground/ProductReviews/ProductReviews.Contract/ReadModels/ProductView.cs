namespace ProductReviews.ReadModels;

/// <summary>
/// Represents a view model of a single product.
/// </summary>
public sealed record ProductView
{
    /// <summary>
    /// Gets the unique identifier of the product.
    /// </summary>
    public ProductId ProductId { get; init; }

    /// <summary>
    /// Gets a value indicating whether the product is currently listed.
    /// </summary>
    public bool IsListed { get; init; }
}
