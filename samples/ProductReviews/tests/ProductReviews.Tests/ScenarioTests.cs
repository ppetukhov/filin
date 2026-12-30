using Filin;

using static ProductReviews.DomainEvents;

namespace ProductReviews.Tests;

public sealed class ScenarioTests
{
    [Fact]
    public void Review_a_product_twice()
    {
        var state = BuildReviewState(
            new V1.OrderPlaced("c1", [new OrderLine("p1", 1)]),
            new V1.ProductReviewed("p1", "c1", 5));

        var result = ReviewProductDecider.Decide(new ReviewProduct("p1", "c1", 5), state);

        Assert.True(result.IsFailure);
        Assert.Equal("PRODUCT_ALREADY_REVIEWED", result.Error.Code);
    }

    [Fact]
    public void Review_a_product_another_customer_has_reviewed()
    {
        var state = BuildReviewState(
            new V1.OrderPlaced("c1", [new OrderLine("p1", 1)]),
            new V1.ProductReviewed("p1", "c2", 5));

        var result = ReviewProductDecider.Decide(new ReviewProduct("p1", "c1", 5), state);

        Assert.True(result.IsSuccess);
        Assert.IsType<V1.ProductReviewed>(result[0].Payload);
    }

    [Fact]
    public void Review_another_product()
    {
        var state = BuildReviewState(
            new V1.OrderPlaced("c1", [new OrderLine("p1", 1), new OrderLine("p2", 2)]),
            new V1.ProductReviewed("p2", "c1", 5));

        var result = ReviewProductDecider.Decide(new ReviewProduct("p1", "c1", 5), state);

        Assert.True(result.IsSuccess);
        Assert.IsType<V1.ProductReviewed>(result[0].Payload);
    }

    [Fact]
    public void Review_a_product_that_was_not_bought()
    {
        var result = ReviewProductDecider.Decide(
            new ReviewProduct("p1", "c1", 5),
            new ProductReviewState());

        Assert.True(result.IsFailure);
        Assert.Equal("UNVERIFIED_PURCHASE", result.Error.Code);
    }

    [Fact]
    public void Review_a_product_only_another_customer_bought()
    {
        var state = BuildReviewState(new V1.OrderPlaced("c2", [new OrderLine("p1", 1)]));

        var result = ReviewProductDecider.Decide(new ReviewProduct("p1", "c1", 5), state);

        Assert.True(result.IsFailure);
        Assert.Equal("UNVERIFIED_PURCHASE", result.Error.Code);
    }

    [Fact]
    public void Review_a_product_the_customer_bought_with_other_products()
    {
        var state = BuildReviewState(
            new V1.OrderPlaced("c1", [new OrderLine("p2", 1), new OrderLine("p1", 3)]));

        var result = ReviewProductDecider.Decide(new ReviewProduct("p1", "c1", 5), state);

        Assert.True(result.IsSuccess);
        Assert.IsType<V1.ProductReviewed>(result[0].Payload);
    }

    [Fact]
    public void Review_a_delisted_product()
    {
        var state = BuildReviewState(
            new V1.OrderPlaced("c1", [new OrderLine("p1", 1)]),
            new V1.ProductDelisted("p1"));

        var result = ReviewProductDecider.Decide(new ReviewProduct("p1", "c1", 5), state);

        Assert.True(result.IsFailure);
        Assert.Equal("PRODUCT_DELISTED", result.Error.Code);
    }

    [Fact]
    public void Delist_a_product_twice()
    {
        var state = BuildDelistState(new V1.ProductDelisted("p1"));

        var result = DelistProductDecider.Decide(new DelistProduct("p1"), state);

        Assert.True(result.IsFailure);
        Assert.Equal("PRODUCT_DELISTED", result.Error.Code);
    }

    [Fact]
    public void Delist_a_product_that_was_reviewed()
    {
        var state = BuildDelistState(new V1.ProductReviewed("p1", "c1", 5));

        var result = DelistProductDecider.Decide(new DelistProduct("p1"), state);

        Assert.True(result.IsSuccess);
        Assert.IsType<V1.ProductDelisted>(result[0].Payload);
    }

    [Fact]
    public void Place_an_order()
    {
        var result = PlaceOrderDecider.Decide(
            new PlaceOrder("c1", [new OrderLine("p1", 1)]),
            new PlaceOrderState());

        Assert.True(result.IsSuccess);
        var evt = Assert.IsType<V1.OrderPlaced>(result[0].Payload);
        Assert.Equal("c1", evt.CustomerId);
        Assert.Equal("p1", Assert.Single(evt.Lines).ProductId);
    }

    [Fact]
    public void Place_an_empty_order()
    {
        var result = PlaceOrderDecider.Decide(new PlaceOrder("c1", []), new PlaceOrderState());

        Assert.True(result.IsFailure);
        Assert.Equal("EMPTY_ORDER", result.Error.Code);
    }

    static ProductReviewState BuildReviewState(params object[] events)
    {
        var state = new ProductReviewState();

        foreach (var evt in events)
        {
            state = ProductReviewStateProjector.Project(CreateSequenced(evt), state);
        }

        return state;
    }

    static ProductDelistState BuildDelistState(params object[] events)
    {
        var state = new ProductDelistState();

        foreach (var evt in events.OfType<V1.ProductDelisted>())
        {
            state = ProductDelistStateProjector.Project(CreateSequenced(evt), state);
        }

        return state;
    }

    static DcbEventSequenced CreateSequenced(object payload) => new(
        new EventPosition(1),
        DateTimeOffset.UtcNow,
        new DcbEvent
        {
            EventType = new EventType(payload.GetType().Name),
            Payload = payload
        });
}
