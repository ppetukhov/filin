using Filin;

using ProductReviews.ReadModels;
using ProductReviews.UseCases;

using static ProductReviews.DomainEvents;

namespace ProductReviews.Deciders;

[Decider]
sealed class ReviewProductDecider : IDecider<ReviewProduct, ProductReviewState>
{
    public static DecideResult Decide(ReviewProduct command) =>
        DomainErrors.Review.NotVerifiedPurchase(command.CustomerId, command.ProductId);

    public static DecideResult Decide(ReviewProduct command, ProductReviewState state)
    {
        if (command.Rating is < 1 or > 5)
        {
            return DomainErrors.Review.InvalidRating(command.Rating);
        }

        if (state.IsDelisted)
        {
            return DomainErrors.Product.Delisted(command.ProductId);
        }

        if (!state.IsBoughtByCustomer)
        {
            return DomainErrors.Review.NotVerifiedPurchase(command.CustomerId, command.ProductId);
        }

        if (state.IsReviewedByCustomer)
        {
            return DomainErrors.Review.AlreadyReviewed(command.CustomerId, command.ProductId);
        }

        return new V1.ProductReviewed(
                command.ProductId, command.CustomerId, command.Rating, command.Comment)
            .ToDcbEvent(command);
    }
}
