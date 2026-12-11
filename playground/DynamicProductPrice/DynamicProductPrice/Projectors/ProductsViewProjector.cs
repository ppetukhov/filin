using System.Collections.Immutable;

using DynamicProductPrice.Exceptions;
using DynamicProductPrice.ReadModels;

using Filin;

using static DynamicProductPrice.DomainEvents;

namespace DynamicProductPrice.Projectors;

[ProjectorId("DynProductsViewProjector")]
[QueryEventTypes("ProductDefined")]
sealed partial class ProductsViewProjector : IProjector<ProductsView>
{
    public static ProductsView Project(DcbEventSequenced domainEvent) =>
        Apply(new(), domainEvent);

    public static ProductsView Project(ProductsView state, DcbEventSequenced domainEvent) =>
        Apply(state, domainEvent);

    static ProductsView Apply(ProductsView state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.ProductDefined evt => state with
            {
                Products = Upsert(state.Products, evt.ProductId, p => p with
                {
                    Name = evt.Name,
                    CurrentPrice = evt.Price,
                    LastUpdatedAt = evt.At,
                    PriceHistory = [new PriceEntry(evt.Price, evt.At)]
                })
            },
            V1.ProductPriceChanged evt => state with
            {
                Products = Update(state.Products, evt.ProductId, p => p with
                {
                    CurrentPrice = evt.NewPrice,
                    LastUpdatedAt = evt.At,
                    PriceHistory = p.PriceHistory.Insert(0, new PriceEntry(evt.NewPrice, evt.At))
                })
            },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };

    static ImmutableArray<ProductView> Upsert(
        ImmutableArray<ProductView> list,
        ProductId id,
        Func<ProductView, ProductView> update)
    {
        var idx = -1;
        foreach (var item in list)
        {
            idx++;
            if (item.Id == id)
            {
                return list.SetItem(idx, update(item));
            }
        }
        return list.Add(update(new ProductView { Id = id }));
    }

    static ImmutableArray<ProductView> Update(
        ImmutableArray<ProductView> list,
        ProductId id,
        Func<ProductView, ProductView> update)
    {
        var idx = -1;
        foreach (var item in list)
        {
            idx++;
            if (item.Id == id)
            {
                return list.SetItem(idx, update(item));
            }
        }
        return list;
    }
}
