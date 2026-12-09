using System.Collections.Immutable;

namespace DynamicProductPrice.ReadModels;

/// <summary>
/// Read model representing a product and its currently valid prices.
/// </summary>
public sealed record ProductView
{
    /// <summary>Gets the unique identifier of the product.</summary>
    public ProductId Id { get; init; }

    /// <summary>Gets the display name of the product.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Gets the current price of the product.</summary>
    public Money CurrentPrice { get; init; }

    /// <summary>Gets the timestamp when the current price was established.</summary>
    public DateTimeOffset LastUpdatedAt { get; init; }

    /// <summary>Gets the history of prices set for this product.</summary>
    public ImmutableList<PriceEntry> PriceHistory { get; init; } = [];
}
