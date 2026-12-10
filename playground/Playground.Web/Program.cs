using System.Text.Json;
using System.Text.Json.Serialization;

using BikeRental.Endpoints;

using DynamicProductPrice.Endpoints;

using Edu.Endpoints;
using Edu.ReadModels;
using Edu.UseCases;

using Filin.DependencyInjection;

using InvoiceNumber.Endpoints;

using LibraryLoans.Endpoints;

using Microsoft.AspNetCore.OpenApi;

using OptInToken.Endpoints;

using PreventRecordDuplication.Endpoints;

using ProductReviews;
using ProductReviews.Endpoints;
using ProductReviews.ReadModels;

using Scalar.AspNetCore;

using UniqueUsername.Endpoints;
using UniqueUsername.UseCases;

using ValueObjects;

var builder = WebApplication.CreateBuilder(args);

// Configure JSON serialization to use string enums (for API responses)
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
    options.SerializerOptions.Converters.Add(new ValueObjectJsonConverter());
});

// Configure OpenAPI to use string enums (for Swagger schema)
builder.Services.Configure<Microsoft.AspNetCore.Http.Json.JsonOptions>(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Add Problem Details support (RFC 7807)
builder.Services.AddProblemDetails();
builder.Services.AddValidation();
builder.Services.AddSingleton(TimeProvider.System);

// Add OpenAPI with native .NET support (respects JsonStringEnumConverter)
builder.Services.AddOpenApi(options =>
{
    _ = options.AddScalarTransformers();
    _ = options.CreateSchemaReferenceId = typeInfo =>
        {
            var defaultId = OpenApiOptions.CreateDefaultSchemaReferenceId(typeInfo);
            if (defaultId is null)
            {
                return null;
            }

            return typeInfo.Type.FullName?.Replace('+', '.') ?? defaultId;
        };
});

builder.Services.AddFilin()
        .AddEventStoreAdoNet()
        .AddProjectionStoreAdoNet()
        .AddTypeManifestAssembly(
            typeof(CreateCourse).Assembly,
            typeof(ReadModelsExtensions).Assembly,
            typeof(RegisterAccount).Assembly,
            typeof(UniqueUsername.Deciders.Constants).Assembly,
            typeof(ReviewView).Assembly,
            typeof(DomainErrors).Assembly,
            typeof(BikeRental.DomainErrors).Assembly,
            typeof(BikeRental.UseCases.AddBikeToFleet).Assembly,
            typeof(LibraryLoans.UseCases.AddCopyToCatalog).Assembly,
            typeof(LibraryLoans.DomainErrors).Assembly,
            typeof(InvoiceNumber.DomainErrors).Assembly,
            typeof(InvoiceNumber.UseCases.CreateInvoice).Assembly,
            typeof(DynamicProductPrice.DomainErrors).Assembly,
            typeof(DynamicProductPrice.UseCases.DefineProduct).Assembly,
            typeof(OptInToken.DomainErrors).Assembly,
            typeof(OptInToken.UseCases.InitiateSignUp).Assembly,
            typeof(PreventRecordDuplication.DomainErrors).Assembly,
            typeof(PreventRecordDuplication.UseCases.PlaceOrder).Assembly
        );

var app = builder.Build();

app.MapOpenApi(); // Native OpenAPI endpoint at /openapi/v1.json
app.MapScalarApiReference(options => _ = options
        .WithTitle("Filin Event Sourcing Playground API")
        .WithDefaultHttpClient(ScalarTarget.CSharp, ScalarClient.HttpClient))
    .RequireHost("*:*"); // Accessible at /scalar/v1

// Redirect root to Scalar UI
app.MapGet("/", () => Results.Redirect("/scalar/v1")).ExcludeFromDescription();

app.UseHttpsRedirection();

app.MapEduEndpoints();
app.MapUniqueUsernameEndpoints();
app.MapProductReviewsEndpoints();
app.MapBikeRentalEndpoints();
app.MapLibraryLoansEndpoints();
app.MapInvoiceEndpoints();
app.MapDynamicProductPriceEndpoints();
app.MapOptInTokenEndpoints();
app.MapPreventRecordDuplicationEndpoints();

app.Run();

/// <summary>
/// Program entry point declaration for integration testing.
/// </summary>
#pragma warning disable CA1515 // Consider making public types internal
public partial class Program { }
#pragma warning restore CA1515 // Consider making public types internal
