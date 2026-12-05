namespace ProductReviews.ReadModels;

/// <summary>
/// Represents the decision state used to validate whether a product may be delisted.
/// </summary>
public sealed record ProductDelistState
{
    /// <summary>
    /// Gets a value indicating whether the product has been delisted.
    /// </summary>
    public bool IsDelisted { get; init; }
}
