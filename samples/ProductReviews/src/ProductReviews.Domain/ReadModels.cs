using System.Collections.Immutable;

namespace ProductReviews;

public sealed record PlaceOrderState
{
    public int OrderCount { get; init; }
}

public sealed record ProductReviewState
{
    public ImmutableHashSet<(string ProductId, string CustomerId)> Purchased { get; init; } = [];

    public ImmutableHashSet<(string ProductId, string CustomerId)> Reviewed { get; init; } = [];

    public ImmutableHashSet<string> Delisted { get; init; } = [];
}

public sealed record ProductDelistState
{
    public ImmutableHashSet<string> Delisted { get; init; } = [];
}
