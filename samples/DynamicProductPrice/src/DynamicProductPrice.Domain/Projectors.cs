using System.Collections.Immutable;

using Filin;

using static DynamicProductPrice.DomainEvents;

namespace DynamicProductPrice;

[Projector("ProductPriceStateProjector", InMemoryOnly = true)]
[QueryEventTypes("ProductDefined", "ProductPriceChanged", "ProductOrdered", "ProductsOrdered")]
[QueryTagParameters("product")]
sealed partial class ProductPriceStateProjector : IProjector<ProductPriceState>
{
    public static ProductPriceState Project(DcbEventSequenced domainEvent) =>
        Apply(new ProductPriceState(), domainEvent);

    public static ProductPriceState Project(DcbEventSequenced domainEvent, ProductPriceState state) =>
        Apply(state, domainEvent);

    static ProductPriceState Apply(ProductPriceState state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.ProductDefined evt => state with
            {
                CurrentPrices = state.CurrentPrices.SetItem(evt.ProductId, evt.Price)
            },
            V1.ProductPriceChanged evt => state with
            {
                CurrentPrices = state.CurrentPrices.SetItem(evt.ProductId, evt.NewPrice),
                ReplacedPrices = AddReplacedPrice(
                    state.ReplacedPrices,
                    evt.ProductId,
                    new ReplacedPrice(evt.OldPrice, evt.OldPriceValidUntil))
            },
            V1.ProductOrdered or V1.ProductsOrdered => state,
            var evt => throw new InvalidOperationException($"Unexpected event type {evt?.GetType().Name}.")
        };

    static ImmutableDictionary<string, ImmutableList<ReplacedPrice>> AddReplacedPrice(
        ImmutableDictionary<string, ImmutableList<ReplacedPrice>> replacedPrices,
        string productId,
        ReplacedPrice replacedPrice) =>
        replacedPrices.SetItem(
            productId,
            replacedPrices.TryGetValue(productId, out var existing)
                ? existing.Insert(0, replacedPrice)
                : [replacedPrice]);
}
