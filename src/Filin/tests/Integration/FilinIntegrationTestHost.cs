using Filin.DependencyInjection;
using Filin.Internal;
using Filin.Storage;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Filin.Tests.Integration;

sealed class FilinIntegrationTestHost : IAsyncDisposable
{
    readonly ServiceProvider _services;
    readonly IHostedService[] _hostedServices;
    readonly ManualTimeProvider _timeProvider;

    FilinIntegrationTestHost(
        ServiceProvider services,
        IHostedService[] hostedServices,
        ManualTimeProvider timeProvider)
    {
        _services = services;
        _hostedServices = hostedServices;
        _timeProvider = timeProvider;
        Mediator = services.GetRequiredService<IMediator>();
        EventStore = services.GetRequiredService<IEventStore>();
        ProjectionStore = services.GetRequiredService<IProjectionStore>();
    }

    public IMediator Mediator { get; }

    public IEventStore EventStore { get; }

    public IProjectionStore ProjectionStore { get; }

    public void FlushProjections() => _timeProvider.FireTimers();

    public static async Task<FilinIntegrationTestHost> StartAsync(
        FilinPostgresFixture fixture,
        bool resetDatabase = true)
    {
        if (resetDatabase)
        {
            await fixture.ResetAsync(TestContext.Current.CancellationToken);
        }

        var timeProvider = new ManualTimeProvider();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddSingleton<TimeProvider>(timeProvider);
        services.AddSingleton(sp => new SaveProjectionBlock(
            sp.GetService<ILoggerFactory>(),
            sp.GetService<IProjectionStore>(),
            timeProvider));

        _ = services.AddFilin();
        _ = services.AddEventStorePostgres(options =>
        {
            options.DataSource = fixture.EventStoreDataSource;
            options.BatchSize = 1000;
            options.SubscriptionEventBuffer = 32;
            options.MaxConcurrentAppendRequests = 8;
        });
        _ = services.AddProjectionStoreAdoNet(options =>
        {
            options.DataSource = fixture.ProjectionStoreDataSource;
        });
        _ = services.AddTypeManifestAssembly(typeof(GetActiveCourses).Assembly);

        var provider = services.BuildServiceProvider();

        try
        {
            var hostedServices = provider.GetServices<IHostedService>().ToArray();

            foreach (var hostedService in hostedServices)
            {
                await hostedService.StartAsync(CancellationToken.None);
            }

            await fixture.WaitForListenerAsync(TestContext.Current.CancellationToken);

            return new FilinIntegrationTestHost(provider, hostedServices, timeProvider);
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
