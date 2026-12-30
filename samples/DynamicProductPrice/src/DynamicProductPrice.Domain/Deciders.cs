using Filin;

using static DynamicProductPrice.DomainEvents;

namespace DynamicProductPrice;

[Decider]
sealed class DefineProductDecider : IDecider<DefineProduct, ProductPriceState>
{
    public static DecideResult Decide(DefineProduct command) => ToEvent(command, exists: false);

    public static DecideResult Decide(DefineProduct command, ProductPriceState state) =>
        ToEvent(command, state.CurrentPrices.ContainsKey(command.ProductId));

    static DecideResult ToEvent(DefineProduct command, bool exists) =>
        exists
            ? DomainErrors.Product.AlreadyDefined(command.ProductId)
            : new V1.ProductDefined(command.ProductId, command.Price).ToDcbEvent(command);
}

[Decider]
sealed class ChangeProductPriceDecider : IDecider<ChangeProductPrice, ProductPriceState>
{
    public static DecideResult Decide(ChangeProductPrice command) =>
        DomainErrors.Product.NotFound(command.ProductId);

    public static DecideResult Decide(ChangeProductPrice command, ProductPriceState state)
    {
        if (!state.CurrentPrices.TryGetValue(command.ProductId, out var oldPrice))
        {
            return DomainErrors.Product.NotFound(command.ProductId);
        }

        return new V1.ProductPriceChanged(
            command.ProductId,
            command.PriceChangeId,
            command.NewPrice,
            oldPrice,
            command.Now.AddMinutes(10)).ToDcbEvent([]);
    }
}

[Decider]
sealed class OrderProductDecider : IDecider<OrderProduct, ProductPriceState>
{
    public static DecideResult Decide(OrderProduct command) =>
        DomainErrors.Product.PriceNoLongerValid(command.ProductId);

    public static DecideResult Decide(OrderProduct command, ProductPriceState state) =>
        state.IsPriceValid(command.ProductId, command.DisplayedPrice, command.Now)
            ? new V1.ProductOrdered(command.ProductId, command.DisplayedPrice).ToDcbEvent(command)
            : DomainErrors.Product.PriceNoLongerValid(command.ProductId);
}

[Decider]
sealed class OrderProductsDecider : IDecider<OrderProducts, ProductPriceState>
{
    public static DecideResult Decide(OrderProducts command) =>
        command.Items.IsDefaultOrEmpty
            ? DomainErrors.Product.CartEmpty()
            : DomainErrors.Product.PriceNoLongerValid(command.Items[0].ProductId);

    public static DecideResult Decide(OrderProducts command, ProductPriceState state)
    {
        if (command.Items.IsDefaultOrEmpty)
        {
            return DomainErrors.Product.CartEmpty();
        }

        foreach (var item in command.Items)
        {
            if (!state.IsPriceValid(item.ProductId, item.Price, command.Now))
            {
                return DomainErrors.Product.PriceNoLongerValid(item.ProductId);
            }
        }

        return new V1.ProductsOrdered(command.Items).ToDcbEvent(command);
    }
}
