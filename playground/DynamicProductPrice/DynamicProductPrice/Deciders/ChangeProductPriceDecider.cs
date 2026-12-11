using DynamicProductPrice.ReadModels;
using DynamicProductPrice.UseCases;

using Filin;

using static DynamicProductPrice.DomainEvents;

namespace DynamicProductPrice.Deciders;

[Decider]
sealed class ChangeProductPriceDecider : IDecider<ChangeProductPrice, ProductPriceState>
{
    /// <inheritdoc/>
    public static DecideResult Decide(ChangeProductPrice command) =>
        DomainErrors.Product.NotFound(command.ProductId);

    /// <inheritdoc/>
    public static DecideResult Decide(ChangeProductPrice command, ProductPriceState state)
    {
        if (!state.Products.ContainsKey(command.ProductId))
        {
            return DomainErrors.Product.NotFound(command.ProductId);
        }

        if (command.NewPrice <= 0)
        {
            return DomainErrors.Product.InvalidPrice(command.NewPrice);
        }

        return new V1.ProductPriceChanged(command.ProductId, command.NewPrice, command.ChangedAt).ToDcbEvent(command);
    }
}
