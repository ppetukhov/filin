using System.Collections.Immutable;

using Filin;

namespace DynamicProductPrice;

public sealed partial record DefineProduct(
    [EventTag("product")] string ProductId,
    decimal Price) : ICommand<ProductPriceState>;

public sealed partial record ChangeProductPrice(
    [EventTag("product")] string ProductId,
    string PriceChangeId,
    decimal NewPrice,
    DateTimeOffset Now) : ICommand<ProductPriceState>;

public sealed partial record OrderProduct(
    [EventTag("product")] string ProductId,
    decimal DisplayedPrice,
    DateTimeOffset Now) : ICommand<ProductPriceState>;

public sealed partial record OrderProducts(
    ImmutableArray<OrderItem> Items,
    DateTimeOffset Now) : ICommand<ProductPriceState>
{
    public Tags GetTags()
    {
        var tags = new Tag[Items.Length];

        for (var i = 0; i < Items.Length; i++)
        {
            tags[i] = $"product:{Items[i].ProductId}";
        }

        return new Tags(tags);
    }
}
