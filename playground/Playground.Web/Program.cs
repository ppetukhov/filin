using System.Text.Json;
using System.Text.Json.Serialization;

using Filin.DependencyInjection;

using Microsoft.AspNetCore.OpenApi;

using Playground.Web.Extensions;

using Scalar.AspNetCore;

using ValueObjects;

var builder = WebApplication.CreateBuilder(args);

// Configure JSON serialization to use string enums (for API responses)
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
    options.SerializerOptions.Converters.Add(new ValueObjectJsonConverter());
});

// Add Problem Details support (RFC 7807)
builder.Services.AddProblemDetails();
builder.Services.AddValidation();
builder.Services.AddHealthChecks();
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
        .AddEventStorePostgres()
        .AddProjectionStoreAdoNet()
        .AddPlaygoundTypeManifestAssemblies();

var app = builder.Build();

app.MapHealthChecks("/health");

app.MapOpenApi(); // Native OpenAPI endpoint at /openapi/v1.json
app.MapScalarApiReference(options => _ = options
        .WithTitle("Filin Event Sourcing Playground API")
        .WithDefaultHttpClient(ScalarTarget.CSharp, ScalarClient.HttpClient))
    .RequireHost("*:*"); // Accessible at /scalar/v1

// Redirect root to Scalar UI
app.MapGet("/", () => Results.Redirect("/scalar/v1")).ExcludeFromDescription();

app.UseHttpsRedirection();

app.MapPlaygroundEndpoints();

app.Run();

/// <summary>
/// Program entry point declaration for integration testing.
/// </summary>
#pragma warning disable CA1515 // Consider making public types internal
public partial class Program { }
#pragma warning restore CA1515 // Consider making public types internal
