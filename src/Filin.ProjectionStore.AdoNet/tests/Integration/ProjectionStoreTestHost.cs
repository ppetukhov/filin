using System.Text.Json;

using Filin.Configuration;
using Filin.DependencyInjection;
using Filin.Storage;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Filin.ProjectionStore.AdoNet.Tests.Integration;

static class IntegrationProjectionTypes
{
    public static readonly ProjectorId TestProjector = new("ProjectionStoreIntegrationProjector");

    public static readonly ProjectorId OtherProjector = new("ProjectionStoreIntegrationOtherProjector");
}

sealed record ProjectionTestPayload(string Name, int Number, string? Note = null);

sealed class JsonProjectionTestStorageSerializer : IStorageSerializer
{
    public Span<byte> Serialize(object input) => JsonSerializer.SerializeToUtf8Bytes(input);

    public object Deserialize(Type returnType, Span<byte> input) =>
        JsonSerializer.Deserialize(input, returnType) ?? throw new JsonException($"Could not deserialize {returnType}.");
}

sealed class ProjectionStoreTestHost : IAsyncDisposable
{
    readonly ServiceProvider _services;

    ProjectionStoreTestHost(ServiceProvider services)
    {
        _services = services;
        Store = services.GetRequiredService<IProjectionStore>();
    }

    public IProjectionStore Store { get; }

    public static async Task<ProjectionStoreTestHost> StartAsync(
        ProjectionStorePostgresFixture fixture,
        Action<ProjectionStoreAdoNetOptions>? configure = null,
        ILoggerFactory? loggerFactory = null)
    {
        await fixture.ResetAsync();

        var serializer = new JsonProjectionTestStorageSerializer();
        var services = new ServiceCollection();
        services.AddOptions();
        services.AddSingleton(loggerFactory ?? NullLoggerFactory.Instance);
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        services.AddSingleton<IStorageSerializer>(serializer);

        _ = services.AddProjectionStoreAdoNet(options =>
        {
            options.DataSource = fixture.AppDataSource;
            options.StorageSerializer = serializer;
            options.ProjectionTypes[IntegrationProjectionTypes.TestProjector] = typeof(ProjectionTestPayload);
            options.ProjectionTypes[IntegrationProjectionTypes.OtherProjector] = typeof(ProjectionTestPayload);
            configure?.Invoke(options);
        });

        var provider = services.BuildServiceProvider();

        try
        {
            return new ProjectionStoreTestHost(provider);
        }
        catch
        {
            await provider.DisposeAsync();
            throw;
        }
    }

    public ValueTask DisposeAsync() => _services.DisposeAsync();
}
