using System.Collections.Immutable;

using DynamicProductPrice.ReadModels;
using DynamicProductPrice.UseCases;

using Filin;

using static DynamicProductPrice.DomainEvents;

namespace DynamicProductPrice.Deciders;

[Decider]
sealed class OrderProductsDecider : IDecider<OrderProducts, ProductPriceState>
{
    /// <inheritdoc/>
    public static DecideResult Decide(OrderProducts command) =>
        DomainErrors.Product.NotFound(command.Items.FirstOrDefault()?.ProductId ?? new ProductId("unknown"));

    /// <inheritdoc/>
    public static DecideResult Decide(OrderProducts command, ProductPriceState state)
    {
        var orderedItemsBuilder = ImmutableArray.CreateBuilder<OrderedItem>();

        foreach (var item in command.Items)
        {
            if (item.Quantity <= 0)
            {
                return DomainErrors.Product.InvalidQuantity(item.ProductId);
            }

            // Verify that the displayed price is currently valid (or within the 10-minute grace period)
            if (!state.IsPriceValid(item.ProductId, item.DisplayedPrice, command.OrderedAt, TimeSpan.FromMinutes(10)))
            {
                return DomainErrors.Product.PriceNoLongerValid(item.ProductId, item.DisplayedPrice);
            }

            orderedItemsBuilder.Add(new OrderedItem(item.ProductId, item.DisplayedPrice, item.Quantity));
        }

        return new V1.ProductsOrdered(command.OrderId, orderedItemsBuilder.ToImmutable(), command.OrderedAt).ToDcbEvent(command);
    }
}
