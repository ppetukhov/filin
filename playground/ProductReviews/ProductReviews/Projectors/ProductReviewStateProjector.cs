using Filin;

using ProductReviews.Exceptions;
using ProductReviews.ReadModels;

using static ProductReviews.DomainEvents;

namespace ProductReviews.Projectors;

[Projector("ProductReviewStateProjector", InMemoryOnly = true)]
[QueryEventTypes(1, "OrderPlaced")]
[QueryTagParameters(1, "product", "customer")]
[QueryEventTypes(2, "ProductReviewed")]
[QueryTagParameters(2, "product", "customer")]
[QueryEventTypes(3, "ProductDelisted")]
[QueryTagParameters(3, "product")]
sealed partial class ProductReviewStateProjector : IProjector<ProductReviewState>
{
    public static ProductReviewState Project(DcbEventSequenced domainEvent) => domainEvent.Event.Payload switch
    {
        V1.OrderPlaced => new ProductReviewState { IsBoughtByCustomer = true },
        V1.ProductDelisted => new ProductReviewState { IsDelisted = true },
        var evt => throw new UnexpectedEventTypeException(evt?.GetType())
    };

    public static ProductReviewState Project(DcbEventSequenced domainEvent, ProductReviewState state) =>
        domainEvent.Event.Payload switch
        {
            V1.OrderPlaced => state with { IsBoughtByCustomer = true },
            V1.ProductReviewed => state with { IsReviewedByCustomer = true },
            V1.ProductDelisted => state with { IsDelisted = true },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };
}
