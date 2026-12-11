using System.Collections.Immutable;

namespace DynamicProductPrice.ReadModels;

/// <summary>
/// Decision state required to validate product definition, price changes, and dynamic price validity during checkout.
/// </summary>
public sealed record ProductPriceState
{
    /// <summary>
    /// Gets the map of price histories indexed by product identifier.
    /// </summary>
    public ImmutableDictionary<ProductId, ImmutableList<PriceEntry>> Products { get; init; } = [];

    /// <summary>
    /// Determines whether a submitted price is currently valid for this product considering the 10-minute grace period.
    /// </summary>
    /// <param name="productId">The target product identifier.</param>
    /// <param name="submittedPrice">The price displayed to the user at checkout.</param>
    /// <param name="now">The current timestamp of the checkout attempt.</param>
    /// <param name="gracePeriod">The grace period duration during which previous prices remain valid (default: 10 minutes).</param>
    /// <returns><c>true</c> if the price is valid; otherwise, <c>false</c>.</returns>
    public bool IsPriceValid(ProductId productId, decimal submittedPrice, DateTimeOffset now, TimeSpan? gracePeriod = null)
    {
        if (!Products.TryGetValue(productId, out var history) || history.IsEmpty)
        {
            return false;
        }

        var effectiveGracePeriod = gracePeriod ?? TimeSpan.FromMinutes(10);
        var currentPrice = history[0].Price;

        // 1. Current price is always valid
        if (submittedPrice == currentPrice)
        {
            return true;
        }

        // 2. Previous prices are valid if set within the grace period (now - EffectiveFrom <= 10 mins)
        for (var i = 1; i < history.Count; i++)
        {
            var entry = history[i];

            // The time when this price was superseded is the EffectiveFrom of the entry above it
            var supersededAt = history[i - 1].EffectiveFrom;

            if (entry.Price == submittedPrice && (now - supersededAt) <= effectiveGracePeriod)
            {
                return true;
            }
        }

        return false;
    }
}
