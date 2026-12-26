using Filin;

using ProductReviews.Exceptions;
using ProductReviews.ReadModels;

using static ProductReviews.DomainEvents;

namespace ProductReviews.Projectors;

[Projector("ProductDelistStateProjector", InMemoryOnly = true)]
[QueryEventTypes("ProductDelisted")]
[QueryTagParameters("product")]
sealed partial class ProductDelistStateProjector : IProjector<ProductDelistState>
{
    /// <inheritdoc/>
    public static ProductDelistState Project(DcbEventSequenced domainEvent) => ToState(domainEvent);

    /// <inheritdoc/>
    public static ProductDelistState Project(DcbEventSequenced domainEvent, ProductDelistState state) =>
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
