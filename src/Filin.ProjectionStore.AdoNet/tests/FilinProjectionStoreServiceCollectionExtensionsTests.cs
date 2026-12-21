using Filin.Configuration;
using Filin.DependencyInjection;
using Filin.Storage;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

using Npgsql;

namespace Filin.ProjectionStore.AdoNet.Tests;

public class FilinProjectionStoreServiceCollectionExtensionsTests
{
    [Fact]
    public void AddProjectionStoreAdoNet_ShouldRegisterServicesAndSingletonStore()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"{ProjectionStoreAdoNetOptions.SectionName}:Invariant"] = "Npgsql",
                [$"{ProjectionStoreAdoNetOptions.SectionName}:ConnectionString"] = "Host=localhost;Database=test"
            })
            .Build();

        services.AddSingleton<IConfiguration>(configuration);
        services.AddSingleton(Mock.Of<IStorageSerializer>());

        _ = services.AddProjectionStoreAdoNet();

        var storeDescriptor = Assert.Single(services, descriptor => descriptor.ServiceType == typeof(IProjectionStore));
        Assert.Equal(ServiceLifetime.Singleton, storeDescriptor.Lifetime);
    }

    [Fact]
    public void AddProjectionStoreAdoNet_WhenConfigureIsNull_ThrowsArgumentNullException()
    {
        var services = new ServiceCollection();

        _ = Assert.Throws<ArgumentNullException>(() => services.AddProjectionStoreAdoNet(null!));
    }

    [Fact]
    public void AddProjectionStoreAdoNet_BindsConfigurationAndAppliesConfigureAction()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"{ProjectionStoreAdoNetOptions.SectionName}:Invariant"] = "Npgsql",
                [$"{ProjectionStoreAdoNetOptions.SectionName}:ConnectionString"] = "Host=config;Database=from-config"
            })
            .Build();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddSingleton(Mock.Of<IStorageSerializer>());
        services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);

        _ = services.AddProjectionStoreAdoNet(options =>
            options.ConnectionString = "Host=override;Database=from-configure");

        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<ProjectionStoreAdoNetOptions>>().Value;

        Assert.Equal("Host=override;Database=from-configure", options.ConnectionString);

        var dataSource = Assert.IsAssignableFrom<NpgsqlDataSource>(options.DataSource);
        using (dataSource)
        {
            var connectionString = new NpgsqlConnectionStringBuilder(dataSource.ConnectionString);
            Assert.Equal("from-configure", connectionString.Database);
        }

        Assert.IsType<ProjectionStore>(provider.GetRequiredService<IProjectionStore>());
    }

    [Fact]
    public void AddProjectionStoreAdoNet_WithSerializerKey_ResolvesKeyedSerializer()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"{ProjectionStoreAdoNetOptions.SectionName}:SerializerKey"] = "custom"
            })
            .Build();
        var keyedSerializer = Mock.Of<IStorageSerializer>();
        using var dataSource = NpgsqlDataSource.Create("Host=localhost;Database=test");
        services.AddSingleton<IConfiguration>(configuration);
        services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddKeyedSingleton("custom", keyedSerializer);

        _ = services.AddProjectionStoreAdoNet(options => options.DataSource = dataSource);

        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<ProjectionStoreAdoNetOptions>>().Value;

        Assert.Same(keyedSerializer, options.StorageSerializer);
        Assert.Same(dataSource, options.DataSource);
        Assert.IsType<ProjectionStore>(provider.GetRequiredService<IProjectionStore>());
    }

    [Fact]
    public void AddProjectionStoreAdoNet_WhenDataSourceIsMissing_ThrowsOptionsValidationException()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"{ProjectionStoreAdoNetOptions.SectionName}:Invariant"] = "Npgsql"
            })
            .Build();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddSingleton(Mock.Of<IStorageSerializer>());
        services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);

        _ = services.AddProjectionStoreAdoNet();

        using var provider = services.BuildServiceProvider();

        _ = Assert.Throws<OptionsValidationException>(() =>
            provider.GetRequiredService<IProjectionStore>());
    }
}
