using System.Collections.Immutable;

using DynamicProductPrice.ReadModels;

using Filin;

using static DynamicProductPrice.DomainEvents;

namespace DynamicProductPrice.Projectors;

[ProjectorId("DynProductPriceStateProjector")]
[QueryEventTypes("ProductDefined", "ProductPriceChanged")]
[QueryTagParameters("product")]
sealed partial class ProductPriceStateProjector : IProjector<ProductPriceState>
{
    public static ProductPriceState Project(DcbEventSequenced domainEvent) => Apply(new ProductPriceState(), domainEvent);

    public static ProductPriceState Project(DcbEventSequenced domainEvent, ProductPriceState state) => Apply(state, domainEvent);

    static ProductPriceState Apply(ProductPriceState state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.ProductDefined evt => state with
            {
                Products = UpdateHistory(state.Products, evt.ProductId, new PriceEntry(evt.Price, evt.At))
            },
            V1.ProductPriceChanged evt => state with
            {
                Products = UpdateHistory(state.Products, evt.ProductId, new PriceEntry(evt.NewPrice, evt.At))
            },
            //var evt => throw new UnexpectedEventTypeException(evt?.GetType()) // failfast
            _ => state
        };

    static ImmutableDictionary<ProductId, ImmutableList<PriceEntry>> UpdateHistory(
        ImmutableDictionary<ProductId, ImmutableList<PriceEntry>> map,
        ProductId productId,
        PriceEntry entry)
    {
        var history = map.TryGetValue(productId, out var list) ? list : [];
        return map.SetItem(productId, history.Insert(0, entry));
    }
}
