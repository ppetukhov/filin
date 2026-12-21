using Filin.DependencyInjection;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Filin.Benchmarks;

sealed class BenchmarkHost : IDisposable
{
    const string DefaultEventStoreConnection =
        "Host=localhost;Port=5432;Database=filin;Username=svc_event_store_app;Password=svc_event_store_app;Application Name=Filin.Benchmarks;Include Error Detail=true";

    const string DefaultProjectionStoreConnection =
        "Host=localhost;Port=5432;Database=filin;Username=svc_projection_store_app;Password=svc_projection_store_app;Application Name=Filin.Benchmarks;Include Error Detail=true";

    readonly ServiceProvider _provider;

    BenchmarkHost(ServiceProvider provider)
    {
        _provider = provider;
    }

    public IMediator Mediator => _provider.GetRequiredService<IMediator>();

    public static BenchmarkHost Create()
    {
        var eventStoreConnection =
            Environment.GetEnvironmentVariable("FILIN_EVENTSTORE_CONNECTION") ?? DefaultEventStoreConnection;

        var projectionStoreConnection =
            Environment.GetEnvironmentVariable("FILIN_PROJECTIONSTORE_CONNECTION") ?? DefaultProjectionStoreConnection;

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:EventStore"] = eventStoreConnection,
                ["ConnectionStrings:ProjectionStore"] = projectionStoreConnection,
                ["Filin:EventStore:ConnectionName"] = "EventStore",
                ["Filin:ProjectionStore:ConnectionName"] = "ProjectionStore",
                ["Filin:ProjectionStore:Invariant"] = "Npgsql"
            })
            .Build();

        var services = new ServiceCollection();

        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();

        services.AddFilin()
            .AddEventStorePostgres()
            .AddProjectionStoreAdoNet()
            .AddTypeManifestAssembly(typeof(DomainEvents.V1.EntityCreated).Assembly);

        return new BenchmarkHost(services.BuildServiceProvider());
    }

    public void Dispose() => _provider.Dispose();
}
