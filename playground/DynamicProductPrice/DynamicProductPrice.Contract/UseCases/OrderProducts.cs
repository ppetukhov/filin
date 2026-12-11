using System.Collections.Immutable;

using DynamicProductPrice.ReadModels;

using Filin;

namespace DynamicProductPrice.UseCases;

/// <summary>
/// Command to place an order for one or more products (shopping cart), validating dynamic prices and grace periods.
/// </summary>
/// <param name="OrderId">The unique identifier for the new order.</param>
/// <param name="Items">The items to purchase along with their displayed prices.</param>
/// <param name="OrderedAt">Timestamp when the order is being placed.</param>
public sealed partial record OrderProducts(
    OrderId OrderId,
    ImmutableArray<CartItemInput> Items,
    DateTimeOffset OrderedAt) : ICommand<ProductPriceState>
{
    /// <summary>
    /// Constructs dynamic tags for order identifier and each ordered product identifier to satisfy DCB requirements.
    /// </summary>
    /// <returns>The combined <see cref="Tags"/> containing order and product tags.</returns>
    public Tags GetTags()
    {
        var tagList = new List<Tag> { $"order:{OrderId.Value}" };
        foreach (var item in Items)
        {
            tagList.Add($"product:{item.ProductId.Value}");
        }
        return [.. tagList];
    }
}
