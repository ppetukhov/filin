using System.Collections.Immutable;

using Filin;

using ProductReviews.Exceptions;
using ProductReviews.ReadModels;

using static ProductReviews.DomainEvents;

namespace ProductReviews.Projectors;

[ProjectorId("ProductReviewsViewProjector")]
[QueryEventTypes("ProductReviewed")]
[QueryTagParameters("product")]
sealed partial class ProductReviewsViewProjector : IProjector<ProductReviewsView>
{
    public static ProductReviewsView Project(DcbEventSequenced domainEvent) => Apply(new ProductReviewsView(), domainEvent);

    public static ProductReviewsView Project(DcbEventSequenced domainEvent, ProductReviewsView s) => Apply(s, domainEvent);

    static ProductReviewsView Apply(ProductReviewsView state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.ProductReviewed evt => state with
            {
                ProductId = evt.ProductId,
                Reviews = Upsert(state.Reviews, evt.CustomerId, r => r with
                {
                    ProductId = evt.ProductId,
                    CustomerId = evt.CustomerId,
                    Rating = evt.Rating,
                    Comment = evt.Comment,
                    ReviewedAt = domainEvent.Timestamp
                })
            },
            var evt => throw new UnexpectedEventTypeException(evt.GetType())
        };

    static ImmutableArray<ReviewView> Upsert(
        ImmutableArray<ReviewView> reviews,
        CustomerId customerId,
        Func<ReviewView, ReviewView> update)
    {
        var idx = -1;

        foreach (var item in reviews)
        {
            idx++;

            if (item.CustomerId == customerId)
            {
                return reviews.SetItem(idx, update(item));
            }
        }

        return reviews.Add(update(new ReviewView { CustomerId = customerId }));
    }
}
