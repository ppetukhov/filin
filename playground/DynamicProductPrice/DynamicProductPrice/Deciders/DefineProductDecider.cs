using DynamicProductPrice.ReadModels;
using DynamicProductPrice.UseCases;

using Filin;

using static DynamicProductPrice.DomainEvents;

namespace DynamicProductPrice.Deciders;

[Decider]
sealed class DefineProductDecider : IDecider<DefineProduct, ProductPriceState>
{
    /// <inheritdoc/>
    public static DecideResult Decide(DefineProduct command) =>
        command.Price <= 0
            ? DomainErrors.Product.InvalidPrice(command.Price)
            : new V1.ProductDefined(command.ProductId, command.Name, command.Price, command.DefinedAt).ToDcbEvent(command);

    /// <inheritdoc/>
    public static DecideResult Decide(DefineProduct command, ProductPriceState state)
    {
        if (state.Products.ContainsKey(command.ProductId))
        {
            return DomainErrors.Product.AlreadyDefined(command.ProductId);
        }

        if (command.Price <= 0)
        {
            return DomainErrors.Product.InvalidPrice(command.Price);
        }

        return new V1.ProductDefined(command.ProductId, command.Name, command.Price, command.DefinedAt).ToDcbEvent(command);
    }
}
