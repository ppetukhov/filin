using Filin;

using ProductReviews.ReadModels;
using ProductReviews.UseCases;

using static ProductReviews.DomainEvents;

namespace ProductReviews.Deciders;

[Decider]
sealed class DelistProductDecider : IDecider<DelistProduct, ProductDelistState>
{
    public static DecideResult Decide(DelistProduct command) => ToEvent(command);

    public static DecideResult Decide(DelistProduct command, ProductDelistState state) =>
        state.IsDelisted
        ? DomainErrors.Product.AlreadyDelisted(command.ProductId)
        : (DecideResult)ToEvent(command);

    static DcbEvent ToEvent(DelistProduct command) => new V1.ProductDelisted(command.ProductId).ToDcbEvent(command);
}
