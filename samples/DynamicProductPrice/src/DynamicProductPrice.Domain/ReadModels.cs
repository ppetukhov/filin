using System.Collections.Immutable;

namespace DynamicProductPrice;

public sealed record ReplacedPrice(decimal Price, DateTimeOffset ValidUntil);

public sealed record ProductPriceState
{
    public ImmutableDictionary<string, decimal> CurrentPrices { get; init; } = [];

    public ImmutableDictionary<string, ImmutableList<ReplacedPrice>> ReplacedPrices { get; init; } = [];

    public bool IsPriceValid(string productId, decimal displayedPrice, DateTimeOffset now)
    {
        if (!CurrentPrices.TryGetValue(productId, out var currentPrice))
        {
            return false;
        }

        if (displayedPrice == currentPrice)
        {
            return true;
        }

        return ReplacedPrices.TryGetValue(productId, out var replaced) &&
            replaced.Any(p => p.Price == displayedPrice && p.ValidUntil > now);
    }
}
