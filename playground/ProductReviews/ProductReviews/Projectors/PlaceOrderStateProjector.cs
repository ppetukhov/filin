using Filin;

using ProductReviews.Exceptions;
using ProductReviews.ReadModels;

using static ProductReviews.DomainEvents;

namespace ProductReviews.Projectors;

[Projector("PlaceOrderStateProjector", InMemoryOnly = true)]
[QueryEventTypes("ProductDelisted")]
[QueryTagParameters("product")]
sealed partial class PlaceOrderStateProjector : IProjector<PlaceOrderState>
{
    public static PlaceOrderState Project(DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.ProductDelisted evt => new PlaceOrderState { Delisted = [evt.ProductId] },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };

    public static PlaceOrderState Project(DcbEventSequenced domainEvent, PlaceOrderState state) =>
        domainEvent.Event.Payload switch
        {
            V1.ProductDelisted evt => state with { Delisted = state.Delisted.Add(evt.ProductId) },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };
}
