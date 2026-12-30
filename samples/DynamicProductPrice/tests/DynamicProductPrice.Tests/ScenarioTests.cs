using Filin;

using static DynamicProductPrice.DomainEvents;

namespace DynamicProductPrice.Tests;

public sealed class ScenarioTests
{
    static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-01-01T12:00:00Z");

    [Fact]
    public void Define_product_with_new_id()
    {
        var result = DefineProductDecider.Decide(new DefineProduct("p1", 123m), new ProductPriceState());

        Assert.True(result.IsSuccess);
        var evt = Assert.IsType<V1.ProductDefined>(result[0].Payload);
        Assert.Equal(("p1", 123m), (evt.ProductId, evt.Price));
    }

    [Fact]
    public void Define_product_with_existing_id()
    {
        var state = BuildState(new V1.ProductDefined("p1", 123m));

        var result = DefineProductDecider.Decide(new DefineProduct("p1", 100m), state);

        Assert.True(result.IsFailure);
        Assert.Equal("PRODUCT_ALREADY_DEFINED", result.Error.Code);
    }

    [Fact]
    public void Change_price_of_a_product()
    {
        var state = BuildState(new V1.ProductDefined("p1", 123m));

        var result = ChangeProductPriceDecider.Decide(
            new ChangeProductPrice("p1", "c1", 134m, Now),
            state);

        Assert.True(result.IsSuccess);
        var evt = Assert.IsType<V1.ProductPriceChanged>(result[0].Payload);
        Assert.Equal(("p1", "c1", 134m, 123m, Now.AddMinutes(10)), (evt.ProductId, evt.PriceChangeId, evt.NewPrice, evt.OldPrice, evt.OldPriceValidUntil));
    }

    [Fact]
    public void Change_price_of_non_existing_product()
    {
        var result = ChangeProductPriceDecider.Decide(
            new ChangeProductPrice("p0", "c1", 134m, Now),
            new ProductPriceState());

        Assert.True(result.IsFailure);
        Assert.Equal("PRODUCT_NOT_FOUND", result.Error.Code);
    }

    [Fact]
    public void Order_product_with_invalid_displayed_price()
    {
        var state = BuildState(new V1.ProductDefined("p1", 123m));

        var result = OrderProductDecider.Decide(new OrderProduct("p1", 100m, Now), state);

        Assert.True(result.IsFailure);
        Assert.Equal("PRICE_NO_LONGER_VALID", result.Error.Code);
    }

    [Fact]
    public void Order_product_with_valid_displayed_price()
    {
        var state = BuildState(new V1.ProductDefined("p1", 123m));

        var result = OrderProductDecider.Decide(new OrderProduct("p1", 123m, Now), state);

        Assert.True(result.IsSuccess);
        Assert.IsType<V1.ProductOrdered>(result[0].Payload);
    }

    [Fact]
    public void Order_product_with_expired_previous_price()
    {
        var state = BuildState(
            new V1.ProductDefined("p1", 123m),
            new V1.ProductPriceChanged("p1", "c1", 134m, 123m, Now.AddMinutes(10)));

        var result = OrderProductDecider.Decide(
            new OrderProduct("p1", 123m, Now.AddMinutes(11)),
            state);

        Assert.True(result.IsFailure);
        Assert.Equal("PRICE_NO_LONGER_VALID", result.Error.Code);
    }

    [Fact]
    public void Order_product_with_previous_price_within_grace_period()
    {
        var state = BuildState(
            new V1.ProductDefined("p1", 123m),
            new V1.ProductPriceChanged("p1", "c1", 134m, 123m, Now.AddMinutes(10)));

        var result = OrderProductDecider.Decide(
            new OrderProduct("p1", 123m, Now.AddMinutes(9)),
            state);

        Assert.True(result.IsSuccess);
        Assert.IsType<V1.ProductOrdered>(result[0].Payload);
    }

    [Fact]
    public void Order_product_with_price_changed_twice_within_grace_period()
    {
        var state = BuildState(
            new V1.ProductDefined("p1", 123m),
            new V1.ProductPriceChanged("p1", "c1", 134m, 123m, Now.AddMinutes(10)),
            new V1.ProductPriceChanged("p1", "c2", 145m, 134m, Now.AddMinutes(15)));

        var result = OrderProductDecider.Decide(
            new OrderProduct("p1", 123m, Now.AddMinutes(9)),
            state);

        Assert.True(result.IsSuccess);
        Assert.IsType<V1.ProductOrdered>(result[0].Payload);
    }

    [Fact]
    public void Order_product_with_valid_new_price()
    {
        var state = BuildState(
            new V1.ProductDefined("p1", 123m),
            new V1.ProductPriceChanged("p1", "c1", 134m, 123m, Now.AddMinutes(10)));

        var result = OrderProductDecider.Decide(
            new OrderProduct("p1", 134m, Now.AddMinutes(9)),
            state);

        Assert.True(result.IsSuccess);
        Assert.IsType<V1.ProductOrdered>(result[0].Payload);
    }

    [Fact]
    public void Order_an_empty_cart()
    {
        var result = OrderProductsDecider.Decide(new OrderProducts([], Now), new ProductPriceState());

        Assert.True(result.IsFailure);
        Assert.Equal("CART_EMPTY", result.Error.Code);
    }

    [Fact]
    public void Order_product_with_a_price_that_was_never_valid()
    {
        var state = BuildState(new V1.ProductDefined("p1", 123m));

        var result = OrderProductsDecider.Decide(
            new OrderProducts([new OrderItem("p1", 100m)], Now),
            state);

        Assert.True(result.IsFailure);
        Assert.Equal("PRICE_NO_LONGER_VALID", result.Error.Code);
    }

    [Fact]
    public void Order_product_with_initial_valid_price()
    {
        var state = BuildState(new V1.ProductDefined("p1", 123m));

        var result = OrderProductsDecider.Decide(
            new OrderProducts([new OrderItem("p1", 123m)], Now),
            state);

        Assert.True(result.IsSuccess);
        Assert.IsType<V1.ProductsOrdered>(result[0].Payload);
    }

    [Fact]
    public void Order_multiple_products_with_one_expired_price()
    {
        var state = BuildState(
            new V1.ProductDefined("p1", 123m),
            new V1.ProductPriceChanged("p1", "c1", 134m, 123m, Now.AddMinutes(10)),
            new V1.ProductDefined("p2", 321m));

        var result = OrderProductsDecider.Decide(
            new OrderProducts([new OrderItem("p1", 123m), new OrderItem("p2", 321m)], Now.AddMinutes(11)),
            state);

        Assert.True(result.IsFailure);
        Assert.Equal("PRICE_NO_LONGER_VALID", result.Error.Code);
    }

    [Fact]
    public void Order_multiple_products_with_valid_prices()
    {
        var state = BuildState(
            new V1.ProductDefined("p1", 123m),
            new V1.ProductPriceChanged("p1", "c1", 134m, 123m, Now.AddMinutes(10)),
            new V1.ProductDefined("p2", 321m));

        var result = OrderProductsDecider.Decide(
            new OrderProducts([new OrderItem("p1", 123m), new OrderItem("p2", 321m)], Now.AddMinutes(9)),
            state);

        Assert.True(result.IsSuccess);
        var evt = Assert.IsType<V1.ProductsOrdered>(result[0].Payload);
        Assert.Equal(2, evt.Items.Length);
    }

    static ProductPriceState BuildState(params object[] events)
    {
        var state = new ProductPriceState();

        foreach (var evt in events)
        {
            state = ProductPriceStateProjector.Project(CreateSequenced(evt), state);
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
