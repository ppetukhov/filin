using Filin;

using ProductReviews.ReadModels;
using ProductReviews.UseCases;

using static ProductReviews.DomainEvents;

namespace ProductReviews.Deciders;

[Decider]
sealed class PlaceOrderDecider : IDecider<PlaceOrder, PlaceOrderState>
{
    public static DecideResult Decide(PlaceOrder command) => ToEvent(command);

    public static DecideResult Decide(PlaceOrder command, PlaceOrderState state)
    {
        // Optional: reject orders containing delisted products
        if (!state.Delisted.IsEmpty)
        {
            return DomainErrors.Product.Delisted(state.Delisted.First());
        }

        return ToEvent(command);
    }

    static DcbEvent ToEvent(PlaceOrder command) =>
        new V1.OrderPlaced(command.CustomerId, [.. command.Lines
            .Select(l => new OrderLine(l.ProductId, l.Quantity))]).ToDcbEvent(command);
}
