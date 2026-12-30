using System.Collections.Immutable;

using Filin;

namespace ProductReviews;

public sealed partial record PlaceOrder(
    string CustomerId,
    ImmutableArray<OrderLine> Lines) : ICommand<PlaceOrderState>
{
    public Tags GetTags()
    {
        var tags = new Tag[Lines.Length + 1];
        var i = 0;
        tags[i++] = $"customer:{CustomerId}";

        foreach (var line in Lines)
        {
            tags[i++] = $"product:{line.ProductId}";
        }

        return new Tags(tags);
    }
}

public sealed partial record ReviewProduct(
    [EventTag("product")] string ProductId,
    [EventTag("customer")] string CustomerId,
    int Rating) : ICommand<ProductReviewState>;

public sealed partial record DelistProduct(
    [EventTag("product")] string ProductId) : ICommand<ProductDelistState>;
