using System.Collections.Immutable;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

using DynamicProductPrice.ReadModels;
using DynamicProductPrice.UseCases;

using Filin;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

using Playground.Web;

using static Microsoft.AspNetCore.Http.TypedResults;

namespace DynamicProductPrice.Endpoints;

static class DynamicProductPrice
{
    /// <summary>
    /// Maps all Dynamic Product Price API endpoints to the routing tree with OpenAPI metadata and route descriptions.
    /// </summary>
    /// <param name="endpoints">The route builder instance.</param>
    /// <returns>The updated route builder instance.</returns>
    public static IEndpointRouteBuilder MapDynamicProductPriceEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("dynamic-product-price")
            .WithTags("Dynamic product price validation");

        MapProductResourceEndpoints(group);
        MapOrderResourceEndpoints(group);

        return endpoints;
    }

    #region 1. Products Resource Endpoints

    static void MapProductResourceEndpoints(IEndpointRouteBuilder group)
    {
        var products = group.MapGroup("products")
            .WithTags("Dynamic product price - Products")
            .WithDescription("Operations for registering products, changing price lists, and querying catalog items.");

        // POST /dynamic-product-price/products — Create product using CreatedAtRoute
        _ = products.MapPost("/", async Task<Results<CreatedAtRoute<ProductResponse>, ProblemHttpResult>> (
                [FromBody] DefineProductRequest req,
                IMediator mediator,
                TimeProvider timeProvider,
                CancellationToken ct) =>
        {
            var productId = req.ProductId ?? new ProductId($"prod-{Guid.NewGuid():N}");
            var now = timeProvider.GetUtcNow();
            var command = new DefineProduct(productId, req.Name, req.Price, now);

            var result = await mediator.ExecuteAsync<DefineProduct, ProductPriceState>(command, ct).ConfigureAwait(false);

            if (!result.IsSuccess)
            {
                return Problem(result.Error);
            }

            var response = new ProductResponse(productId, req.Name, req.Price, now);
            return CreatedAtRoute(response, "DynGetProductById", new { productId = productId.Value });
        })
        .WithName("DynDefineProduct")
        .WithSummary("Register a new product in the catalog with an initial price")
        .WithDescription("Registers a new product with its display name and initial price. The initial price takes effect immediately.");

        // GET /dynamic-product-price/products — List all products
        _ = products.MapGet("/", async Task<Ok<ProductsView>> (
                IMediator mediator,
                CancellationToken ct) =>
        {
            var res = await mediator.QueryAsync<GetAllProducts, ProductsView>(new(), ct).ConfigureAwait(false);
            return Ok(res ?? new ProductsView());
        })
        .WithName("DynGetAllProducts")
        .WithSummary("Retrieve all catalog products")
        .WithDescription("Returns the complete collection of products along with their current prices and price histories.");

        // GET /dynamic-product-price/products/{productId} — Get product details
        _ = products.MapGet("/{productId}", async Task<Results<Ok<ProductView>, NotFound>> (
                [Description("Unique string identifier of the product (e.g., 'prod-101')")] ProductId productId,
                IMediator mediator,
                CancellationToken ct) =>
        {
            var res = await mediator.QueryAsync<GetProduct, ProductView>(new(productId), ct).ConfigureAwait(false);
            return res is not null ? Ok(res) : NotFound();
        })
        .WithName("DynGetProductById")
        .WithSummary("Retrieve details and price history for a specific product")
        .WithDescription("Returns full product information, current price, and historical price log by ProductId.");

        // PUT /dynamic-product-price/products/{productId}/price — Change price
        _ = products.MapPut("/{productId}/price", async Task<Results<NoContent, ProblemHttpResult>> (
                [Description("Unique identifier of the product being updated (e.g., 'prod-101')")] ProductId productId,
                [FromBody] ChangePriceRequest req,
                IMediator mediator,
                TimeProvider timeProvider,
                CancellationToken ct) =>
        {
            var now = timeProvider.GetUtcNow();
            var command = new ChangeProductPrice(productId, req.Price, now);
            var result = await mediator.ExecuteAsync<ChangeProductPrice, ProductPriceState>(command, ct).ConfigureAwait(false);

            return result.IsSuccess
                ? NoContent()
                : Problem(result.Error);
        })
        .WithName("DynChangeProductPrice")
        .WithSummary("Update product price (initiates 10-minute grace period for previous price)")
        .WithDescription("Updates the price of a product. Filin DCB ensures that previous prices remain valid for checkout during a 10-minute grace period.");
    }

    #endregion

    #region 2. Orders Resource Endpoints

    static void MapOrderResourceEndpoints(IEndpointRouteBuilder group)
    {
        var orders = group.MapGroup("orders")
            .WithTags("Dynamic product price - Orders")
            .WithDescription("Operations for creating shopping cart orders and retrieving order details.");

        // GET /dynamic-product-price/orders — List all orders
        _ = orders.MapGet("/", async Task<Ok<OrdersView>> (
                IMediator mediator,
                CancellationToken ct) =>
        {
            var res = await mediator.QueryAsync<GetAllOrders, OrdersView>(new(), ct).ConfigureAwait(false);
            return Ok(res ?? new());
        })
        .WithName("DynGetAllOrders")
        .WithSummary("Retrieve all placed orders")
        .WithDescription("Returns the complete collection of all placed orders across all products.");

        // POST /dynamic-product-price/orders — Place order
        _ = orders.MapPost("/", async Task<Results<CreatedAtRoute<OrderResponse>, ProblemHttpResult>> (
                [FromBody] PlaceOrderRequest req,
                IMediator mediator,
                TimeProvider timeProvider,
                CancellationToken ct) =>
        {
            var orderId = new OrderId($"order-{Guid.NewGuid():N}");
            var now = timeProvider.GetUtcNow();
            var items = req.Items.Select(i => new CartItemInput(i.ProductId, i.DisplayedPrice, i.Quantity)).ToImmutableArray();

            var command = new OrderProducts(orderId, items, now);
            var result = await mediator.ExecuteAsync<OrderProducts, ProductPriceState>(command, ct).ConfigureAwait(false);

            if (!result.IsSuccess)
            {
                return Problem(result.Error);
            }

            var total = (Money)items.Sum(i => i.DisplayedPrice * i.Quantity);
            var response = new OrderResponse(orderId, total, now);

            return CreatedAtRoute(response, "DynGetOrderById", new { orderId = orderId.Value });
        })
        .WithName("DynPlaceOrder")
        .WithSummary("Place a shopping cart order with dynamic price validation")
        .WithDescription("Places an order for one or more products. Validates that displayed prices match current product prices" +
            " OR fall within the 10-minute grace period.");

        // GET /dynamic-product-price/orders/{orderId} — Get order details
        _ = orders.MapGet("/{orderId}", async Task<Results<Ok<OrderView>, NotFound>> (
                [Description("Unique string identifier of the order (e.g., 'order-88192')")] OrderId orderId,
                IMediator mediator,
                CancellationToken ct) =>
        {
            var res = await mediator.QueryAsync<GetOrder, OrderView>(new(orderId), ct).ConfigureAwait(false);
            return res is not null ? Ok(res) : NotFound();
        })
        .WithName("DynGetOrderById")
        .WithSummary("Retrieve details for a specific order")
        .WithDescription("Returns full detail for a placed order by OrderId.");
    }

    #endregion

    static ProblemHttpResult Problem(DomainRuleError err) => err.Problem("dynamic-product-price");
}

#pragma warning disable CA1515 // Consider making public types internal

/// <summary>
/// Request payload for registering a product.
/// </summary>
/// <param name="ProductId">Optional client-supplied ProductId. Auto-generated if omitted.</param>
/// <param name="Name">Display name of the product.</param>
/// <param name="Price">Initial price amount.</param>
public sealed record DefineProductRequest(
    ProductId? ProductId,
    string Name,
    Money Price);

/// <summary>
/// Request payload for changing a product price.
/// </summary>
/// <param name="Price">New updated price amount.</param>
public sealed record ChangePriceRequest(Money Price);

/// <summary>
/// Request item payload inside an order placement request.
/// </summary>
/// <param name="ProductId">Target product identifier.</param>
/// <param name="DisplayedPrice">Price displayed to customer at checkout.</param>
/// <param name="Quantity">Quantity to purchase.</param>
public sealed record OrderItemRequest(
    ProductId ProductId,
    Money DisplayedPrice,
    int Quantity);

/// <summary>
/// Request payload for placing a shopping cart order.
/// </summary>
/// <param name="Items">Items being purchased in the order.</param>
public sealed record PlaceOrderRequest(
    [Required, MinLength(1)] ImmutableArray<OrderItemRequest> Items);

/// <summary>
/// Response payload representing a registered product.
/// </summary>
/// <param name="ProductId">Unique identifier of the registered product.</param>
/// <param name="Name">Display name of the product.</param>
/// <param name="Price">Initial price amount.</param>
/// <param name="DefinedAt">Timestamp when the product was defined.</param>
public sealed record ProductResponse(
    ProductId ProductId,
    string Name,
    Money Price,
    DateTimeOffset DefinedAt);

/// <summary>
/// Response payload representing a confirmed order.
/// </summary>
/// <param name="OrderId">Unique identifier of the confirmed order.</param>
/// <param name="TotalAmount">Total monetary amount of the order.</param>
/// <param name="OrderedAt">Timestamp when the order was placed.</param>
public sealed record OrderResponse(
    OrderId OrderId,
    Money TotalAmount,
    DateTimeOffset OrderedAt);

#pragma warning disable CA1515 // Consider making public types internal
