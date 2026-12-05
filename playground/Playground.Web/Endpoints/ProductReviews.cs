
using System.ComponentModel.DataAnnotations;

using Filin;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

using ProductReviews;
using ProductReviews.ReadModels;
using ProductReviews.UseCases;

using static Microsoft.AspNetCore.Http.TypedResults;

namespace Playground.Web.Endpoints;

static class ProductReviews
{
    public static void MapProductReviewsEndpoints(this IEndpointRouteBuilder app)
    {
        var rootRoute = app.MapGroup("product-reviews").WithTags("Product reviews");
        var products = rootRoute.MapGroup("products");
        var product = products.MapGroup("{productId}");
        var reviews = product.MapGroup("reviews");

        _ = rootRoute.MapPost("/orders",
            async Task<Results<Created, ProblemHttpResult>> (
                PlaceOrderRequest request,
                IMediator mediator,
                CancellationToken ct) =>
            {
                var command = new PlaceOrder(
                    request.CustomerId,
                    [.. request.Lines
                        .Select(l => new OrderLineInput(l.ProductId, l.Quantity))]);

                var result = await mediator.ExecuteAsync<PlaceOrder, PlaceOrderState>(command, ct).ConfigureAwait(false);

                return result.IsSuccess ? Created() : Problem(result.Error);
            })
            .WithName("PlaceOrder")
            .WithSummary("Place an order")
            .WithDescription(
                "Places an order for one or more products on behalf of a customer. " +
                "The resulting OrderPlaced event is tagged with the customer and with each " +
                "ordered product, which authorizes the customer to review those products " +
                "(verified purchases only).");

        _ = reviews.MapPost("/", async Task<Results<CreatedAtRoute, ProblemHttpResult>> (
                ProductId productId,
                [FromBody] ReviewProductRequest req,
                IMediator mediator,
                CancellationToken ct) =>
                {
                    var command = new ReviewProduct(productId, req.CustomerId, req.Rating, req.Comment);
                    var result = await mediator.ExecuteAsync<ReviewProduct, ProductReviewState>(command, ct).ConfigureAwait(false);

                    return result.IsSuccess
                        ? CreatedAtRoute(
                            "GetReview",
                            new { productId, customerId = req.CustomerId })
                        : Problem(result.Error);
                })
            .WithName("CreateReview")
            .WithSummary("Creates a review for a product.")
            .WithDescription("A customer can review a product only once." +
                " Returns 422 if the customer has already reviewed this product or if the rating is invalid.");

        _ = products.MapGet("/", async Task<Ok<ProductsView>> (
                IMediator mediator,
                CancellationToken ct) =>
                    {
                        var result = await mediator.QueryAsync<GetAllProducts, ProductsView>(
                            new GetAllProducts(), ct).ConfigureAwait(false);

                        return Ok(result ?? new ProductsView());
                    })
            .WithName("GetAllProducts")
            .WithSummary("Retrieves all products.")
            .WithDescription("Returns the full collection of product view models. Returns an empty collection when no products exist.");

        _ = product.MapDelete("/",
            async (ProductId productId, IMediator mediator, CancellationToken ct) =>
            {
                var command = new DelistProduct(productId);
                var result = await mediator.ExecuteAsync<DelistProduct, ProductDelistState>(command, ct).ConfigureAwait(false);

                return result.IsSuccess ? Results.NoContent() : Problem(result.Error);
            })
            .WithName("DelistProduct")
            .WithSummary("Delist a product")
            .WithDescription(
                "Removes a product from sale so that it can no longer be reviewed. " +
                "Rejects the request if the product has already been delisted.");



        _ = reviews.MapGet("/{customerId}", async Task<Results<Ok<ReviewView>, NotFound>> (
                ProductId productId,
                CustomerId customerId,
                IMediator mediator,
                CancellationToken ct) =>
            {
                var review = await mediator.QueryAsync<GetReview, ReviewView>(
                    new GetReview(productId, customerId), ct).ConfigureAwait(false);

                return review is null ? NotFound() : Ok(review);
            })
            .WithName("GetReview")
            .WithSummary("Retrieves a single review by product and customer.")
            .WithDescription("Returns the review view model, or 404 when no review exists for the given product and customer.");

        _ = reviews.MapGet("/", async Task<Ok<ProductReviewsView>> (
                ProductId productId,
                IMediator mediator,
                CancellationToken ct) =>
            {
                var result = await mediator.QueryAsync<GetProductReviews, ProductReviewsView>(
                    new GetProductReviews(productId), ct).ConfigureAwait(false);

                return Ok(result ?? new ProductReviewsView { ProductId = productId });
            })
            .WithName("GetProductReviews")
            .WithSummary("Retrieves all reviews for a product.")
            .WithDescription("Returns the collection of review view models for the product." +
                " Returns an empty collection when no reviews exist.");
    }

    static ProblemHttpResult Problem(DomainRuleError err) =>
        TypedResults.Problem(
            type: $"urn:product-reviews:error:{err.Code.ToLowerInvariant()}",
            detail: err.Message,
            title: "Business rule violation",
            statusCode: StatusCodes.Status422UnprocessableEntity);
}

#pragma warning disable CA1515 // Consider making public types internal

/// <summary>
/// Represents the request body for creating a review.
/// </summary>
public record ReviewProductRequest(CustomerId CustomerId, int Rating, [MaxLength(1000)] string? Comment);

/// <summary>
/// Request body for placing an order.
/// </summary>
/// <param name="CustomerId">The customer placing the order.</param>
/// <param name="Lines">The ordered lines.</param>
public sealed record PlaceOrderRequest(
    CustomerId CustomerId,
    IReadOnlyList<PlaceOrderLineRequest> Lines);

/// <summary>
/// A single order line in the request body.
/// </summary>
public sealed record PlaceOrderLineRequest(ProductId ProductId, int Quantity);

#pragma warning restore CA1515 // Consider making public types internal
