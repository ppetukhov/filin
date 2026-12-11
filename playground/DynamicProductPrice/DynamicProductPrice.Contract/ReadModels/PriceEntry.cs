namespace DynamicProductPrice.ReadModels;

/// <summary>
/// Represents a historical price record for a product.
/// </summary>
/// <param name="Price">The monetary price value.</param>
/// <param name="EffectiveFrom">Timestamp when this price became effective.</param>
public sealed record PriceEntry(Money Price, DateTimeOffset EffectiveFrom);
