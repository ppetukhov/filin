using Filin.Configuration;
using Filin.ProjectionStore.AdoNet.Tests.Internal;
using Filin.Storage;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Moq;

using Npgsql;

namespace Filin.ProjectionStore.AdoNet.Tests;

public class ProjectionStoreAdoNetOptionsProviderTests
{
    [Fact]
    public void PostConfigure_ShouldCopyProjectionTypesFromTypeManifestOptions()
    {
        var projectorId = new ProjectorId("ActiveCoursesProjector");
        var manifestOptions = new TypeManifestOptions();
        manifestOptions.ProjectionTypes[projectorId] = typeof(ActiveCourses);

        var typeManifestOptions = Options.Create(manifestOptions);
        var serviceProviderMock = new Mock<IServiceProvider>();

        var provider = new ProjectionStoreAdoNetOptionsProvider(serviceProviderMock.Object, typeManifestOptions);

        var options = new ProjectionStoreAdoNetOptions
        {
            StorageSerializer = Mock.Of<IStorageSerializer>(),
            DataSource = new TestDbDataSource()
        };

        provider.PostConfigure(nameof(ProjectionStoreAdoNetOptions), options);

        Assert.True(options.ProjectionTypes.ContainsKey(projectorId));
        Assert.Equal(typeof(ActiveCourses), options.ProjectionTypes[projectorId]);
    }

    [Fact]
    public void PostConfigure_ShouldFallbackToDefaultStorageSerializer_WhenSerializerKeyIsNull()
    {
        var manifestOptions = Options.Create(new TypeManifestOptions());
        var defaultSerializer = Mock.Of<IStorageSerializer>();

        var serviceProviderMock = new Mock<IServiceProvider>();
        serviceProviderMock
            .Setup(sp => sp.GetService(typeof(IStorageSerializer)))
            .Returns(defaultSerializer);

        var provider = new ProjectionStoreAdoNetOptionsProvider(serviceProviderMock.Object, manifestOptions);

        var options = new ProjectionStoreAdoNetOptions
        {
            SerializerKey = null,
            StorageSerializer = null!,
            DataSource = new TestDbDataSource()
        };

        provider.PostConfigure(nameof(ProjectionStoreAdoNetOptions), options);

        Assert.Same(defaultSerializer, options.StorageSerializer);
    }

    [Fact]
    public void PostConfigure_WhenConnectionStringConfigured_CreatesNpgsqlDataSource()
    {
        var services = new ServiceCollection();
        using var serviceProvider = services.BuildServiceProvider();
        var provider = new ProjectionStoreAdoNetOptionsProvider(
            serviceProvider,
            Options.Create(new TypeManifestOptions()));
        var options = new ProjectionStoreAdoNetOptions
        {
            Invariant = "Npgsql",
            ConnectionString = "Host=localhost;Database=from-connection-string",
            StorageSerializer = Mock.Of<IStorageSerializer>(),
            DataSource = null!
        };

        provider.PostConfigure(nameof(ProjectionStoreAdoNetOptions), options);

        var dataSource = Assert.IsAssignableFrom<NpgsqlDataSource>(options.DataSource);
        using (dataSource)
        {
            var connectionString = new NpgsqlConnectionStringBuilder(dataSource.ConnectionString);
            Assert.Equal("from-connection-string", connectionString.Database);
        }
    }

    [Fact]
    public void PostConfigure_WhenConnectionNameConfigured_UsesNamedConnectionString()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:ProjectionDb"] = "Host=localhost;Database=from-connection-name"
            })
            .Build();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        using var serviceProvider = services.BuildServiceProvider();
        var provider = new ProjectionStoreAdoNetOptionsProvider(
            serviceProvider,
            Options.Create(new TypeManifestOptions()));
        var options = new ProjectionStoreAdoNetOptions
        {
            Invariant = "Npgsql",
            ConnectionName = "ProjectionDb",
            StorageSerializer = Mock.Of<IStorageSerializer>(),
            DataSource = null!
        };

        provider.PostConfigure(nameof(ProjectionStoreAdoNetOptions), options);

        var dataSource = Assert.IsAssignableFrom<NpgsqlDataSource>(options.DataSource);
        using (dataSource)
        {
            var connectionString = new NpgsqlConnectionStringBuilder(dataSource.ConnectionString);
            Assert.Equal("from-connection-name", connectionString.Database);
        }
    }

    [Fact]
    public void PostConfigure_WhenDataSourceAlreadyConfigured_KeepsIt()
    {
        var dataSource = new TestDbDataSource();
        var serializer = Mock.Of<IStorageSerializer>();
        var services = new ServiceCollection();
        using var serviceProvider = services.BuildServiceProvider();
        var provider = new ProjectionStoreAdoNetOptionsProvider(
            serviceProvider,
            Options.Create(new TypeManifestOptions()));
        var options = new ProjectionStoreAdoNetOptions
        {
            Invariant = "Npgsql",
            ConnectionString = "Host=localhost;Database=should-not-be-used",
            DataSource = dataSource,
            StorageSerializer = serializer
        };

        provider.PostConfigure(nameof(ProjectionStoreAdoNetOptions), options);

        Assert.Same(dataSource, options.DataSource);
        Assert.Same(serializer, options.StorageSerializer);
    }

    [Fact]
    public void PostConfigure_WhenSerializerKeyConfigured_UsesKeyedSerializer()
    {
        var keyedSerializer = Mock.Of<IStorageSerializer>();
        var services = new ServiceCollection();
        services.AddKeyedSingleton("custom", keyedSerializer);
        using var serviceProvider = services.BuildServiceProvider();
        var provider = new ProjectionStoreAdoNetOptionsProvider(
            serviceProvider,
            Options.Create(new TypeManifestOptions()));
        var options = new ProjectionStoreAdoNetOptions
        {
            SerializerKey = "custom",
            StorageSerializer = null!,
            DataSource = new TestDbDataSource()
        };

        provider.PostConfigure(nameof(ProjectionStoreAdoNetOptions), options);

        Assert.Same(keyedSerializer, options.StorageSerializer);
    }

    [Fact]
    public void PostConfigure_WhenSerializerIsNotRegistered_Throws()
    {
        var services = new ServiceCollection();
        using var serviceProvider = services.BuildServiceProvider();
        var provider = new ProjectionStoreAdoNetOptionsProvider(
            serviceProvider,
            Options.Create(new TypeManifestOptions()));
        var options = new ProjectionStoreAdoNetOptions
        {
            StorageSerializer = null!,
            DataSource = new TestDbDataSource()
        };

        _ = Assert.Throws<InvalidOperationException>(() =>
            provider.PostConfigure(nameof(ProjectionStoreAdoNetOptions), options));
    }

    sealed class ActiveCourses { }
}
