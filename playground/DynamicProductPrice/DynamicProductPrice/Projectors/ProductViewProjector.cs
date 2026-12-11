using DynamicProductPrice.Exceptions;
using DynamicProductPrice.ReadModels;

using Filin;

using static DynamicProductPrice.DomainEvents;

namespace DynamicProductPrice.Projectors;

[ProjectorId("DynProductViewProjector")]
[QueryEventTypes("ProductDefined", "ProductPriceChanged")]
[QueryTagParameters("product")]
sealed partial class ProductViewProjector : IProjector<ProductView>
{
    /// <inheritdoc/>
    public static ProductView Project(DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.ProductDefined evt => new ProductView
            {
                Id = evt.ProductId,
                Name = evt.Name,
                CurrentPrice = evt.Price,
                LastUpdatedAt = evt.At,
                PriceHistory = [new PriceEntry(evt.Price, evt.At)]
            },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };

    /// <inheritdoc/>
    public static ProductView Project(DcbEventSequenced domainEvent, ProductView state) =>
        domainEvent.Event.Payload switch
        {
            V1.ProductPriceChanged evt => state with
            {
                CurrentPrice = evt.NewPrice,
                LastUpdatedAt = evt.At,
                PriceHistory = state.PriceHistory.Insert(0, new PriceEntry(evt.NewPrice, evt.At))
            },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };
}
