using BikeRental;

using DynamicProductPrice;

using Edu;

using InvoiceNumber;

using LibraryLoans;

using OptInToken;

using PreventRecordDuplication;

using ProductReviews;

using UniqueUsername;

namespace Playground.Web.Extensions;

static class EndpointRouteBuilderExtensions
{
    internal static IEndpointRouteBuilder MapPlaygroundEndpoints(this IEndpointRouteBuilder builder) => builder
        .MapEduEndpoints()
        .MapBikeRentalEndpoints()
        .MapDynamicProductPriceEndpoints()
        .MapInvoiceEndpoints()
        .MapLibraryLoansEndpoints()
        .MapOptInTokenEndpoints()
        .MapPreventRecordDuplicationEndpoints()
        .MapProductReviewsEndpoints()
        .MapUniqueUsernameEndpoints()
        ;
}
