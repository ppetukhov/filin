using Filin;

using static ProductReviews.DomainEvents;

namespace ProductReviews;

[Projector("PlaceOrderStateProjector", InMemoryOnly = true)]
[QueryEventTypes("OrderPlaced")]
[QueryTagParameters("customer", "product")]
sealed partial class PlaceOrderStateProjector : IProjector<PlaceOrderState>
{
    public static PlaceOrderState Project(DcbEventSequenced domainEvent) =>
        Apply(new PlaceOrderState(), domainEvent);

    public static PlaceOrderState Project(DcbEventSequenced domainEvent, PlaceOrderState state) =>
        Apply(state, domainEvent);

    static PlaceOrderState Apply(PlaceOrderState state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.OrderPlaced => state with { OrderCount = state.OrderCount + 1 },
            var evt => throw Unexpected(evt)
        };

    internal static InvalidOperationException Unexpected(object? payload) =>
        new($"Unexpected event type {payload?.GetType().Name}.");
}

[Projector("ProductReviewStateProjector", InMemoryOnly = true)]
[QueryEventTypes(1, "OrderPlaced", "ProductReviewed")]
[QueryTagParameters(1, "product", "customer")]
[QueryEventTypes(2, "ProductDelisted")]
[QueryTagParameters(2, "product")]
sealed partial class ProductReviewStateProjector : IProjector<ProductReviewState>
{
    public static ProductReviewState Project(DcbEventSequenced domainEvent) =>
        Apply(new ProductReviewState(), domainEvent);

    public static ProductReviewState Project(DcbEventSequenced domainEvent, ProductReviewState state) =>
        Apply(state, domainEvent);

    static ProductReviewState Apply(ProductReviewState state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.OrderPlaced evt => state with
            {
                Purchased = AddPurchases(state.Purchased, evt)
            },
            V1.ProductReviewed evt => state with
            {
                Reviewed = state.Reviewed.Add((evt.ProductId, evt.CustomerId))
            },
            V1.ProductDelisted evt => state with
            {
                Delisted = state.Delisted.Add(evt.ProductId)
            },
            var evt => throw PlaceOrderStateProjector.Unexpected(evt)
        };

    static System.Collections.Immutable.ImmutableHashSet<(string ProductId, string CustomerId)> AddPurchases(
        System.Collections.Immutable.ImmutableHashSet<(string ProductId, string CustomerId)> purchased,
        V1.OrderPlaced evt)
    {
        foreach (var line in evt.Lines)
        {
            purchased = purchased.Add((line.ProductId, evt.CustomerId));
        }

        return purchased;
    }
}

[Projector("ProductDelistStateProjector", InMemoryOnly = true)]
[QueryEventTypes("ProductDelisted")]
[QueryTagParameters("product")]
sealed partial class ProductDelistStateProjector : IProjector<ProductDelistState>
{
    public static ProductDelistState Project(DcbEventSequenced domainEvent) =>
        Apply(new ProductDelistState(), domainEvent);

    public static ProductDelistState Project(DcbEventSequenced domainEvent, ProductDelistState state) =>
        Apply(state, domainEvent);

    static ProductDelistState Apply(ProductDelistState state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.ProductDelisted evt => state with { Delisted = state.Delisted.Add(evt.ProductId) },
            var evt => throw PlaceOrderStateProjector.Unexpected(evt)
        };
}
