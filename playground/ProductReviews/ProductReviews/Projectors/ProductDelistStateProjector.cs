using Filin;

using ProductReviews.Exceptions;
using ProductReviews.ReadModels;

using static ProductReviews.DomainEvents;

namespace ProductReviews.Projectors;

[ProjectorId("ProductDelistStateProjector")]
[QueryEventTypes("ProductDelisted")]
[QueryTagParameters("product")]
sealed partial class ProductDelistStateProjector : IProjector<ProductDelistState>
{
    /// <inheritdoc/>
    public static ProductDelistState Project(DcbEventSequenced domainEvent) => ToState(domainEvent);

    /// <inheritdoc/>
    public static ProductDelistState Project(ProductDelistState state, DcbEventSequenced domainEvent) =>
        ToState(domainEvent);

    static ProductDelistState ToState(DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.ProductDelisted => new()
            {
                IsDelisted = true
            },
            var evt => throw new UnexpectedEventTypeException(evt.GetType())
        };
}
