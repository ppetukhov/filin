using Filin.DependencyInjection;

namespace Playground.Web.Extensions;

static class ServiceCollectionExtensions
{
    internal static IServiceCollection AddPlaygoundTypeManifestAssemblies(this IServiceCollection services) =>
        services.AddTypeManifestAssembly(
            typeof(Edu.DomainErrors).Assembly,
            typeof(Edu.UseCases.CreateCourse).Assembly,
            typeof(UniqueUsername.DomainErrors).Assembly,
            typeof(UniqueUsername.UseCases.RegisterAccount).Assembly,
            typeof(ProductReviews.DomainErrors).Assembly,
            typeof(ProductReviews.UseCases.PlaceOrder).Assembly,
            typeof(BikeRental.DomainErrors).Assembly,
            typeof(BikeRental.UseCases.AddBikeToFleet).Assembly,
            typeof(LibraryLoans.DomainErrors).Assembly,
            typeof(LibraryLoans.UseCases.AddCopyToCatalog).Assembly,
            typeof(InvoiceNumber.DomainErrors).Assembly,
            typeof(InvoiceNumber.UseCases.CreateInvoice).Assembly,
            typeof(DynamicProductPrice.DomainErrors).Assembly,
            typeof(DynamicProductPrice.UseCases.DefineProduct).Assembly,
            typeof(OptInToken.DomainErrors).Assembly,
            typeof(OptInToken.UseCases.InitiateSignUp).Assembly,
            typeof(PreventRecordDuplication.DomainErrors).Assembly,
            typeof(PreventRecordDuplication.UseCases.PlaceOrder).Assembly
        );
}
