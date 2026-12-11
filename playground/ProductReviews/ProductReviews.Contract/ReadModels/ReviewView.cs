namespace ProductReviews.ReadModels;

/// <summary>
/// Read model representing a single product review.
/// </summary>
public sealed record ReviewView
{
    /// <summary>
    /// The reviewed product.
    /// </summary>
    public ProductId ProductId { get; init; }

    /// <summary>
    /// The customer who wrote the review.
    /// </summary>
    public CustomerId CustomerId { get; init; }

    /// <summary>
    /// The rating given.
    /// </summary>
    public int Rating { get; init; }

    /// <summary>
    /// The optional comment.
    /// </summary>
    public string? Comment { get; init; }

    /// <summary>
    /// The instant the review was recorded.
    /// </summary>
    public DateTimeOffset ReviewedAt { get; init; }
}
