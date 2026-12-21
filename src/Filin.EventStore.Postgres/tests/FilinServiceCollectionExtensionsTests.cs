using System.Threading.Channels;

using Filin.Configuration;
using Filin.DependencyInjection;
using Filin.EventStore.Postgres.DataFlow;
using Filin.EventStore.Postgres.Internal;
using Filin.EventStore.Postgres.Tests.Internal;
using Filin.Storage;
using Filin.Storage.DataFlow;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

using Npgsql;

using Xunit;

namespace Filin.EventStore.Postgres.Tests;

public sealed class FilinServiceCollectionExtensionsTests
{
    [Fact]
    public void AddEventStorePostgres_WhenConfigureNull_Throws()
    {
        var services = new ServiceCollection();

        _ = Assert.Throws<ArgumentNullException>(() => services.AddEventStorePostgres(null!));
    }

    [Fact]
    public void AddEventStorePostgres_RegistersServicesAndBindsConfiguration()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:EventStore"] = "Host=localhost;Database=test",
                ["Filin:EventStore:ConnectionName"] = "EventStore",
                ["Filin:EventStore:SerializerKey"] = "custom"
            })
            .Build();

        using var dataSource = NpgsqlDataSource.Create("Host=localhost;Database=test");
        var serializer = new TestStorageSerializer();
        var services = new ServiceCollection();
        services.AddSingleton<Microsoft.Extensions.Logging.ILoggerFactory>(Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance);
        services.AddSingleton<IConfiguration>(configuration);
        services.AddSingleton<IStorageSerializer>(serializer);

        _ = services.AddEventStorePostgres(options =>
        {
            options.DataSource = dataSource;
            options.StorageSerializer = serializer;
            options.BatchSize = 17;
        });

        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<EventStorePostgresOptions>>().Value;

        Assert.Equal("EventStore", options.ConnectionName);
        Assert.Equal("custom", options.SerializerKey);
        Assert.Equal(17, options.BatchSize);
        Assert.Same(dataSource, options.DataSource);
        Assert.Same(serializer, options.StorageSerializer);
        Assert.IsType<global::Filin.EventStore.Postgres.EventStore>(provider.GetRequiredService<IEventStore>());
        Assert.IsType<AppendEventsBlock>(provider.GetRequiredService<IAppendEventsBlock>());
        Assert.NotNull(provider.GetRequiredService<PgCommandFactory>());
        Assert.Contains(services, d => d.ServiceType == typeof(Channel<EventStreamMessage>));
        Assert.Contains(services, d => d.ServiceType == typeof(ChannelWriter<EventStreamMessage>));
        Assert.Contains(services, d => d.ServiceType == typeof(IHostedService) && d.ImplementationType == typeof(EventStreamingService));
    }

    [Fact]
    public void AddEventStorePostgres_CalledTwice_DoesNotDuplicateSingletonRegistrations()
    {
        var services = new ServiceCollection();
        _ = services.AddEventStorePostgres();
        _ = services.AddEventStorePostgres();

        Assert.Single(services, d => d.ServiceType == typeof(IEventStore));
        Assert.Single(services, d => d.ServiceType == typeof(IAppendEventsBlock));
        Assert.Single(services, d => d.ServiceType == typeof(PgCommandFactory));
        Assert.Single(services, d => d.ServiceType == typeof(Channel<EventStreamMessage>));
        Assert.Single(services, d => d.ServiceType == typeof(IHostedService) && d.ImplementationType == typeof(EventStreamingService));
    }

    [Fact]
    public void AddEventStorePostgres_WhenConnectionMissing_OptionsValidationFails()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        services.AddSingleton<IStorageSerializer>(new TestStorageSerializer());
        _ = services.AddEventStorePostgres();

        using var provider = services.BuildServiceProvider();

        _ = Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<EventStorePostgresOptions>>().Value);
    }

    [Fact]
    public void AddEventStorePostgres_WhenConfiguredConnectionNameMissing_OptionsValidationFails()
    {
        var configuration = new ConfigurationBuilder().Build();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddSingleton<IStorageSerializer>(new TestStorageSerializer());
        _ = services.AddEventStorePostgres(options => options.ConnectionName = "Unknown");

        using var provider = services.BuildServiceProvider();

        _ = Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<EventStorePostgresOptions>>().Value);
    }
}
