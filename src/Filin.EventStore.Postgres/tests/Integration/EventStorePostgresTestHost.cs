using System.Text.Json;

using Filin.Configuration;
using Filin.DependencyInjection;
using Filin.Storage;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Filin.EventStore.Postgres.Tests.Integration;

static class IntegrationTestEvents
{
    public static readonly EventType TestEventType = new("EventStoreIntegrationEvent");

    public static readonly EventType OtherEventType = new("EventStoreIntegrationOtherEvent");
}

sealed record EventStoreTestPayload(string Name, int Number, string? Data = null);

sealed class JsonTestStorageSerializer : IStorageSerializer
{
    public Span<byte> Serialize(object input) => JsonSerializer.SerializeToUtf8Bytes(input);

    public object Deserialize(Type returnType, Span<byte> input) =>
        JsonSerializer.Deserialize(input, returnType) ?? throw new JsonException($"Could not deserialize {returnType}.");
}

sealed class EventStorePostgresTestHost : IAsyncDisposable
{
    readonly ServiceProvider _services;
    readonly IHostedService[] _hostedServices;

    EventStorePostgresTestHost(ServiceProvider services, IHostedService[] hostedServices)
    {
        _services = services;
        _hostedServices = hostedServices;
        Store = services.GetRequiredService<IEventStore>();
    }

    public IEventStore Store { get; }

    public static async Task<EventStorePostgresTestHost> StartAsync(
        EventStorePostgresFixture fixture,
        Action<EventStorePostgresOptions>? configure = null,
        ILoggerFactory? loggerFactory = null)
    {
        await fixture.ResetAsync();

        var serializer = new JsonTestStorageSerializer();
        var services = new ServiceCollection();
        services.AddOptions();
        services.AddSingleton(loggerFactory ?? NullLoggerFactory.Instance);
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        services.AddSingleton<IStorageSerializer>(serializer);

        _ = services.AddEventStorePostgres(options =>
        {
            options.DataSource = fixture.AppDataSource;
            options.StorageSerializer = serializer;
            options.EventTypes[IntegrationTestEvents.TestEventType] = typeof(EventStoreTestPayload);
            options.EventTypes[IntegrationTestEvents.OtherEventType] = typeof(EventStoreTestPayload);
            options.BatchSize = 1000;
            options.SubscriptionEventBuffer = 32;
            options.MaxConcurrentAppendRequests = 8;
            configure?.Invoke(options);
        });

        var provider = services.BuildServiceProvider();

        try
        {
            var hostedServices = provider.GetServices<IHostedService>().ToArray();

            foreach (var hostedService in hostedServices)
            {
                await hostedService.StartAsync(CancellationToken.None);
            }

            await fixture.WaitForListenerAsync();

            return new EventStorePostgresTestHost(provider, hostedServices);
        }
        catch
        {
            await provider.DisposeAsync();
            throw;
        }
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var hostedService in _hostedServices.Reverse())
        {
            await hostedService.StopAsync(CancellationToken.None);
        }

        await _services.DisposeAsync();
    }
}
