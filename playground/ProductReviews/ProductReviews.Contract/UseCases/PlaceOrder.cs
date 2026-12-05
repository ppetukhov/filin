using Filin;

using ProductReviews.ReadModels;

namespace ProductReviews.UseCases;

/// <summary>
/// Command that requests placement of an order.
/// </summary>
/// <param name="CustomerId">The customer placing the order.</param>
/// <param name="Lines">The ordered lines.</param>
public sealed record PlaceOrder(
    CustomerId CustomerId,
    IReadOnlyList<OrderLineInput> Lines) : ICommand<PlaceOrderState>
{
    /// <inheritdoc/>
    public Tags GetTags()
    {
        var tags = new Tag[Lines.Count + 1];
        var i = 0;

        tags[i++] = $"customer:{CustomerId}";

        foreach (var line in Lines)
        {
            tags[i++] = $"product:{line.ProductId}";
        }

        return new Tags(tags);
    }
}

/// <summary>
/// Input model for an order line.
/// </summary>
/// <param name="ProductId">The ordered product.</param>
/// <param name="Quantity">The quantity ordered.</param>
public sealed record OrderLineInput(ProductId ProductId, int Quantity);
