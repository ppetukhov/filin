using Filin;

using static ProductReviews.DomainEvents;

namespace ProductReviews;

[Decider]
sealed class PlaceOrderDecider : IDecider<PlaceOrder, PlaceOrderState>
{
    public static DecideResult Decide(PlaceOrder command) => ToEvent(command);

    public static DecideResult Decide(PlaceOrder command, PlaceOrderState state) => ToEvent(command);

    static DecideResult ToEvent(PlaceOrder command) =>
        command.Lines.IsDefaultOrEmpty
            ? DomainErrors.Order.EmptyLines()
            : new V1.OrderPlaced(command.CustomerId, command.Lines).ToDcbEvent(command);
}

[Decider]
sealed class ReviewProductDecider : IDecider<ReviewProduct, ProductReviewState>
{
    public static DecideResult Decide(ReviewProduct command) =>
        DomainErrors.Review.NotVerifiedPurchase(command.CustomerId, command.ProductId);

    public static DecideResult Decide(ReviewProduct command, ProductReviewState state)
    {
        if (state.Delisted.Contains(command.ProductId))
        {
            return DomainErrors.Product.Delisted(command.ProductId);
        }

        if (!state.Purchased.Contains((command.ProductId, command.CustomerId)))
        {
            return DomainErrors.Review.NotVerifiedPurchase(command.CustomerId, command.ProductId);
        }

        if (state.Reviewed.Contains((command.ProductId, command.CustomerId)))
        {
            return DomainErrors.Review.AlreadyReviewed(command.CustomerId, command.ProductId);
        }

        if (command.Rating is < 1 or > 5)
        {
            return DomainErrors.Review.InvalidRating(command.Rating);
        }

        return new V1.ProductReviewed(command.ProductId, command.CustomerId, command.Rating)
            .ToDcbEvent(command);
    }
}

[Decider]
sealed class DelistProductDecider : IDecider<DelistProduct, ProductDelistState>
{
    public static DecideResult Decide(DelistProduct command) => ToEvent(command, delisted: false);

    public static DecideResult Decide(DelistProduct command, ProductDelistState state) =>
        ToEvent(command, state.Delisted.Contains(command.ProductId));

    static DecideResult ToEvent(DelistProduct command, bool delisted) =>
        delisted
            ? DomainErrors.Product.Delisted(command.ProductId)
            : new V1.ProductDelisted(command.ProductId).ToDcbEvent(command);
}
