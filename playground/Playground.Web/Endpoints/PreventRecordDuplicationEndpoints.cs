using System.ComponentModel;

using Filin;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

using Playground.Web.Extensions;

using PreventRecordDuplication.ReadModels;
using PreventRecordDuplication.UseCases;

using static Microsoft.AspNetCore.Http.TypedResults;

namespace PreventRecordDuplication;

static class PreventRecordDuplicationEndpoints
{
    /// <summary>
    /// Maps all Prevent Record Duplication API endpoints.
    /// </summary>
    /// <param name="builder">The endpoint route builder.</param>
    /// <returns>The updated route builder.</returns>
    public static IEndpointRouteBuilder MapPreventRecordDuplicationEndpoints(this IEndpointRouteBuilder builder)
    {
        var group = builder.MapGroup("prevent-record-duplication")
            .WithTags("Prevent Record Duplication");

        var orders = group.MapGroup("orders");

        // POST /prevent-record-duplication/orders — Place an order with idempotency token
        _ = orders.MapPost("/", async Task<Results<CreatedAtRoute<PlaceOrderResponse>, ProblemHttpResult>> (
                [FromHeader(Name = "X-Idempotency-Token"),
                 Description("Optional client-supplied idempotency token via HTTP header. Highest resolution priority.")]
                string? headerToken,
                [FromBody] PlaceOrderRequest req,
                IMediator mediator,
                CancellationToken ct) =>
        {
            var orderId = req.OrderId ?? new OrderId($"ord-{Guid.NewGuid():N}");
            var tokenStr = !string.IsNullOrWhiteSpace(headerToken)
                ? headerToken
                : req.IdempotencyToken?.Value ?? $"tok-{Guid.NewGuid():N}";
            var token = new IdempotencyToken(tokenStr);

            var command = new PlaceOrder(orderId, token, req.CustomerName);
            var result = await mediator.ExecuteAsync<PlaceOrder, OrderPlacementState>(command, ct).ConfigureAwait(false);

            if (!result.IsSuccess)
            {
                return Problem(result.Error);
            }

            var response = new PlaceOrderResponse(orderId, token, req.CustomerName);
            return CreatedAtRoute(response, "GetPreventDupOrderById", new { orderId = orderId.Value });
        })
        .WithName("PlaceOrderWithIdempotency")
        .WithSummary("Place an order with client-generated idempotency token")
        .WithDescription("Guarantees that repeated requests with the same idempotency token will be rejected with 422 Unprocessable Entity.\n\n" +
            "Idempotency token resolution priority:\n" +
            "1. 'X-Idempotency-Token' HTTP header (highest priority)\n" +
            "2. 'idempotencyToken' property in JSON request body\n" +
            "3. Server auto-generated token (fallback)");

        // GET /prevent-record-duplication/orders/{orderId} — Get order details
        _ = orders.MapGet("/{orderId}", async Task<Results<Ok<OrderView>, NotFound>> (
                [Description("Unique order identifier")] OrderId orderId,
                IMediator mediator,
                CancellationToken ct) =>
        {
            var res = await mediator.QueryAsync<GetOrderById, OrderView>(new GetOrderById(orderId), ct).ConfigureAwait(false);
            return res is not null ? Ok(res) : NotFound();
        })
        .WithName("GetPreventDupOrderById")
        .WithSummary("Retrieve an order by ID")
        .WithDescription("Returns details for a placed order by OrderId.");

        // GET /prevent-record-duplication/orders — List all orders
        _ = orders.MapGet("/", async Task<Ok<OrdersView>> (
                IMediator mediator,
                CancellationToken ct) =>
        {
            var res = await mediator.QueryAsync<GetAllOrders, OrdersView>(new GetAllOrders(), ct).ConfigureAwait(false);
            return Ok(res ?? new OrdersView());
        })
        .WithName("GetAllPreventDupOrders")
        .WithSummary("Retrieve all placed orders")
        .WithDescription("Returns a collection of all orders placed in the system.");

        return builder;
    }

    static ProblemHttpResult Problem(DomainRuleError err) => err.Problem("prevent-record-duplication");
}

#pragma warning disable CA1515 // Consider making public types internal

/// <summary>
/// Request payload for placing an order with optional client-supplied idempotency token and OrderId.
/// </summary>
/// <param name="OrderId">Optional client-supplied OrderId. Auto-generated if omitted.</param>
/// <param name="IdempotencyToken">Optional idempotency token. Can also be supplied via X-Idempotency-Token HTTP header.</param>
/// <param name="CustomerName">Name of the customer placing the order.</param>
public sealed record PlaceOrderRequest(
    OrderId? OrderId,
    IdempotencyToken? IdempotencyToken,
    string CustomerName);

/// <summary>
/// Response payload representing a successfully placed order.
/// </summary>
/// <param name="OrderId">Unique identifier of the placed order.</param>
/// <param name="IdempotencyToken">The idempotency token linked to the order.</param>
/// <param name="CustomerName">Name of the customer.</param>
public sealed record PlaceOrderResponse(
    OrderId OrderId,
    IdempotencyToken IdempotencyToken,
    string CustomerName);

#pragma warning disable CA1515 // Consider making public types internal
