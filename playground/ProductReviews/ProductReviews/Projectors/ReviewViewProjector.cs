using Filin;

using ProductReviews.Exceptions;
using ProductReviews.ReadModels;

using static ProductReviews.DomainEvents;

namespace ProductReviews.Projectors;

[Projector("ReviewViewProjector", InMemoryOnly = true)]
[QueryEventTypes("ProductReviewed")]
[QueryTagParameters("product", "customer")]
sealed partial class ReviewViewProjector : IProjector<ReviewView>
{
    public static ReviewView Project(DcbEventSequenced domainEvent) => domainEvent.Event.Payload switch
    {
        V1.ProductReviewed evt => new ReviewView
        {
            ProductId = evt.ProductId,
            CustomerId = evt.CustomerId,
            Rating = evt.Rating,
            Comment = evt.Comment,
            ReviewedAt = domainEvent.Timestamp
        },
        var evt => throw new UnexpectedEventTypeException(evt.GetType())
    };

    public static ReviewView Project(DcbEventSequenced domainEvent, ReviewView state) =>
        domainEvent.Event.Payload switch
        {
            V1.ProductReviewed evt => state with
            {
                ProductId = evt.ProductId,
                CustomerId = evt.CustomerId,
                Rating = evt.Rating,
                Comment = evt.Comment,
                ReviewedAt = domainEvent.Timestamp
            },
            var evt => throw new UnexpectedEventTypeException(evt.GetType())
        };
}
