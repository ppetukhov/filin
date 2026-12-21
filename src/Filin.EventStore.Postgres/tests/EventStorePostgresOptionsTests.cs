using System.ComponentModel.DataAnnotations;

using Filin.Configuration;
using Filin.EventStore.Postgres.Tests.Internal;
using Filin.Storage;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Moq;

using Npgsql;

using Xunit;

namespace Filin.EventStore.Postgres.Tests;

public sealed class EventStorePostgresOptionsTests
{
    [Fact]
    public void Defaults_AreExpected()
    {
        var options = CreateOptions();

        Assert.Equal("Filin:EventStore", EventStorePostgresOptions.SectionName);
        Assert.Equal(2, options.MaxConcurrentAppendRequests);
        Assert.Equal(1000, options.BatchSize);
        Assert.Equal(1000, options.SubscriptionEventBuffer);
        Assert.Equal(1000, options.AppendBoundedCapacity);
        Assert.NotNull(options.Backoff);
        Assert.Equal(TimeSpan.FromMilliseconds(10), options.Backoff.InitalDelay);
        Assert.Equal(TimeSpan.FromMinutes(1), options.Backoff.MaxDelay);
        Assert.True(options.Backoff.UseJitter);
    }

    [Fact]
    public void Validate_WhenConnectionSourceMissing_ReturnsError()
    {
        var options = CreateOptions();
        options.DataSource = null!;

        var results = options.Validate(new ValidationContext(options)).ToList();

        var result = Assert.Single(results);
        Assert.Contains("Required 'ConnectionString' or 'ConnectionName' or 'DataSource'", result.ErrorMessage, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Host=localhost;Database=test", null)]
    [InlineData(null, "EventStore")]
    public void Validate_WhenConnectionSourcePresent_ReturnsSuccess(string? connectionString, string? connectionName)
    {
        var options = CreateOptions();
        options.ConnectionString = connectionString;
        options.ConnectionName = connectionName;
        options.DataSource = connectionString is null ? null! : NpgsqlDataSource.Create(connectionString);

        try
        {
            Assert.Empty(options.Validate(new ValidationContext(options)));
        }
        finally
        {
            options.DataSource?.Dispose();
        }
    }

    [Fact]
    public void GeneratedValidator_WhenRangeValueInvalid_ReturnsError()
    {
        var options = CreateOptions();
        options.MaxConcurrentAppendRequests = 0;
        options.BatchSize = 0;
        options.SubscriptionEventBuffer = 10_001;
        options.AppendBoundedCapacity = -2;

        var validator = new EventStorePostgresOptionsValidator();
        var result = validator.Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains(nameof(EventStorePostgresOptions.MaxConcurrentAppendRequests), result.FailureMessage, StringComparison.Ordinal);
        Assert.Contains(nameof(EventStorePostgresOptions.BatchSize), result.FailureMessage, StringComparison.Ordinal);
        Assert.Contains(nameof(EventStorePostgresOptions.SubscriptionEventBuffer), result.FailureMessage, StringComparison.Ordinal);
        Assert.Contains(nameof(EventStorePostgresOptions.AppendBoundedCapacity), result.FailureMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void ConnectionNameValidator_WhenNameEmpty_ReturnsSuccess()
    {
        var validator = new EventStorePostgresOptionsConnectionNameValidator(CreateConfiguration([]));
        var options = CreateOptions();

        var result = validator.Validate(null, options);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public void ConnectionNameValidator_WhenConnectionMissing_ReturnsFailure()
    {
        var validator = new EventStorePostgresOptionsConnectionNameValidator(CreateConfiguration([]));
        var options = CreateOptions();
        options.ConnectionName = "Missing";

        var result = validator.Validate("Named", options);

        Assert.True(result.Failed);
        Assert.Contains("ConnectionName", result.FailureMessage, StringComparison.Ordinal);
        Assert.Contains("'Missing'", result.FailureMessage, StringComparison.Ordinal);
        Assert.Contains("not found", result.FailureMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void ConnectionNameValidator_WhenConnectionExists_ReturnsSuccess()
    {
        var configuration = CreateConfiguration(new Dictionary<string, string?>
        {
            ["ConnectionStrings:EventStore"] = "Host=localhost;Database=test"
        });
        var validator = new EventStorePostgresOptionsConnectionNameValidator(configuration);
        var options = CreateOptions();
        options.ConnectionName = "EventStore";

        var result = validator.Validate(null, options);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public void ConnectionNameValidator_WhenOptionsNull_Throws()
    {
        var validator = new EventStorePostgresOptionsConnectionNameValidator(CreateConfiguration([]));

        _ = Assert.Throws<ArgumentNullException>(() => validator.Validate(null, null!));
    }

    [Fact]
    public void PostConfigure_CopiesEventTypes_AndKeepsExistingDataSource()
    {
        var serializer = Mock.Of<IStorageSerializer>();
        var eventType = new EventType("UserCreated");
        var manifest = new TypeManifestOptions();
        manifest.EventTypes[eventType] = typeof(SamplePayload);

        var services = new ServiceCollection();
        services.AddSingleton(serializer);
        using var provider = services.BuildServiceProvider();

        using var dataSource = NpgsqlDataSource.Create("Host=localhost;Database=test");
        var options = CreateOptions();
        options.DataSource = dataSource;
        options.StorageSerializer = serializer;

        var sut = new EventStorePostgresOptionsProvider(provider, Options.Create(manifest));
        sut.PostConfigure(null, options);

        Assert.Same(dataSource, options.DataSource);
        Assert.Same(typeof(SamplePayload), options.EventTypes[eventType]);
        Assert.Same(serializer, options.StorageSerializer);
    }

    [Fact]
    public void PostConfigure_WhenConnectionName_ResolvesConnectionStringAndCreatesDataSource()
    {
        var configuration = CreateConfiguration(new Dictionary<string, string?>
        {
            ["ConnectionStrings:EventStore"] = "Host=localhost;Database=test"
        });
        var serializer = Mock.Of<IStorageSerializer>();

        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddSingleton(serializer);
        using var provider = services.BuildServiceProvider();

        var options = CreateOptions();
        options.ConnectionName = "EventStore";
        options.DataSource = null!;
        options.StorageSerializer = serializer;

        var sut = new EventStorePostgresOptionsProvider(provider, Options.Create(new TypeManifestOptions()));
        sut.PostConfigure(null, options);

        try
        {
            Assert.NotNull(options.DataSource);
        }
        finally
        {
            options.DataSource?.Dispose();
        }
    }

    [Fact]
    public void PostConfigure_WhenConnectionString_ResolvesSerializerByKeyAndCreatesDataSource()
    {
        var configuration = CreateConfiguration([]);
        var defaultSerializer = Mock.Of<IStorageSerializer>();
        var keyedSerializer = Mock.Of<IStorageSerializer>();

        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddSingleton(defaultSerializer);
        services.AddKeyedSingleton("custom", keyedSerializer);
        using var provider = services.BuildServiceProvider();

        var options = CreateOptions();
        options.ConnectionString = "Host=localhost;Database=test";
        options.SerializerKey = "custom";
        options.DataSource = null!;
        options.StorageSerializer = null!;

        var sut = new EventStorePostgresOptionsProvider(provider, Options.Create(new TypeManifestOptions()));
        sut.PostConfigure(null, options);

        try
        {
            Assert.NotNull(options.DataSource);
            Assert.Same(keyedSerializer, options.StorageSerializer);
        }
        finally
        {
            options.DataSource?.Dispose();
        }
    }

    [Fact]
    public void PostConfigure_WhenSerializerKeyMissing_UsesDefaultSerializer()
    {
        var services = new ServiceCollection();
        var defaultSerializer = Mock.Of<IStorageSerializer>();
        services.AddSingleton(defaultSerializer);
        using var provider = services.BuildServiceProvider();
        using var dataSource = NpgsqlDataSource.Create("Host=localhost;Database=test");

        var options = CreateOptions();
        options.DataSource = dataSource;
        options.SerializerKey = null;
        options.StorageSerializer = null!;

        var sut = new EventStorePostgresOptionsProvider(provider, Options.Create(new TypeManifestOptions()));
        sut.PostConfigure(null, options);

        Assert.Same(defaultSerializer, options.StorageSerializer);
    }

    static EventStorePostgresOptions CreateOptions() => new()
    {
        Backoff = new EventStorePostgresBackoff(),
        StorageSerializer = new TestStorageSerializer(),
        DataSource = null!
    };

    static IConfiguration CreateConfiguration(Dictionary<string, string?> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();

    sealed class SamplePayload;
}
