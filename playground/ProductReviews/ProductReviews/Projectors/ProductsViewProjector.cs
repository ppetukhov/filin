using System.Collections.Immutable;

using Filin;

using ProductReviews.Exceptions;
using ProductReviews.ReadModels;

using static ProductReviews.DomainEvents;

namespace ProductReviews.Projectors;

[ProjectorId("ProductsViewProjector")]
[QueryEventTypes("ProductListed", "ProductDelisted")]
sealed partial class ProductsViewProjector : IProjector<ProductsView>
{
    /// <summary>
    /// Initializes the view from the first relevant event.
    /// </summary>
    public static ProductsView Project(DcbEventSequenced e) => Apply(new ProductsView(), e);

    /// <summary>
    /// Evolves the view with a subsequent relevant event.
    /// </summary>
    public static ProductsView Project(DcbEventSequenced e, ProductsView s) => Apply(s, e);

    static ProductsView Apply(ProductsView s, DcbEventSequenced e) => e.Event.Payload switch
    {
        V1.ProductListed evt => s with
        {
            Products = Upsert(s.Products, evt.ProductId, p => p with { IsListed = true })
        },
        V1.ProductDelisted evt => s with
        {
            Products = Upsert(s.Products, evt.ProductId, p => p with { IsListed = false })
        },
        var evt => throw new UnexpectedEventTypeException(evt?.GetType())
    };

    static ImmutableArray<ProductView> Upsert(
        ImmutableArray<ProductView> products,
        ProductId productId,
        Func<ProductView, ProductView> update)
    {
        var idx = -1;

        foreach (var item in products)
        {
            idx++;

            if (item.ProductId == productId)
            {
                return products.SetItem(idx, update(item));
            }
        }

        return products.Add(update(new ProductView { ProductId = productId }));
    }
}
