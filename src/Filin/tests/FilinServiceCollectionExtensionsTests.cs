using Filin.Configuration;
using Filin.DependencyInjection;
using Filin.Internal;
using Filin.Storage;
using Filin.Storage.DataFlow;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Filin.Tests;

public class FilinServiceCollectionExtensionsTests
{
    [Fact]
    public void AddFilin_ShouldRegisterRequiredCoreServices()
    {
        // Arrange - Setup service collection and mock storage dependencies with Moq
        var services = new ServiceCollection();

        // Register mock storage services required by HandlersFactory
        services.AddSingleton<IEventStore>(new StubEventStore());
        services.AddSingleton<IAppendEventsBlock>(new StubAppendEventsBlock());

        // Act - Register Filin framework dependencies
        services.AddFilin();
        using var serviceProvider = services.BuildServiceProvider();

        // Assert - Verify Mediator and Serializer resolve successfully from DI container
        Assert.NotNull(serviceProvider.GetService<IMediator>());
        Assert.NotNull(serviceProvider.GetService<IStorageSerializer>());
    }

    [Fact]
    public void AddFilin_WhenCalledTwice_ShouldNotDuplicateRegistrations()
    {
        var services = new ServiceCollection();
        _ = services.AddFilin().AddFilin();

        Assert.Single(services, static d => d.ServiceType == typeof(IMediator));
        Assert.Single(services, static d => d.ServiceType == typeof(IStorageSerializer) && d.ServiceKey is null);
        Assert.Single(services, static d => d.ServiceType == typeof(IStorageSerializer) && Equals(d.ServiceKey, "json"));
        Assert.Single(services, static d => d.ServiceType == typeof(HandlersFactory));
        Assert.Single(services, static d => d.ServiceType == typeof(SaveProjectionBlock));
        Assert.Single(services, static d => d.ServiceType == typeof(LRUCache<ProjectionId, Task<Projection?>>));
    }

    [Fact]
    public void AddFilin_ShouldPreserveCustomStorageSerializer()
    {
        var customSerializer = new CustomStorageSerializer();
        var services = new ServiceCollection();
        services.AddSingleton<IStorageSerializer>(customSerializer);
        _ = services.AddFilin();
        using var provider = services.BuildServiceProvider();

        Assert.Same(customSerializer, provider.GetRequiredService<IStorageSerializer>());
        Assert.NotNull(provider.GetRequiredKeyedService<IStorageSerializer>("json"));
        Assert.NotSame(customSerializer, provider.GetRequiredKeyedService<IStorageSerializer>("json"));
    }

    [Fact]
    public void AddFilin_ShouldRegisterOptionsProvidersAndSerializerKey()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IEventStore>(new StubEventStore());
        services.AddSingleton<IAppendEventsBlock>(new StubAppendEventsBlock());
        services.AddSingleton(NullLoggerFactory.Instance);
        _ = services.AddFilin();
        _ = services.AddTypeManifestAssembly(typeof(GetActiveCourses).Assembly);
        using var provider = services.BuildServiceProvider();

        var filinOptions = provider.GetRequiredService<IOptions<FilinOptions>>().Value;
        var manifestOptions = provider.GetRequiredService<IOptions<TypeManifestOptions>>().Value;

        Assert.True(filinOptions.ProjectorProxyTypes.ContainsKey(typeof(ActiveCourses)));
        Assert.True(filinOptions.ProjectorProxyTypes.ContainsKey(typeof(StudentCourseSubscriptionState)));
        Assert.True(filinOptions.DeciderProxyTypes.ContainsKey((typeof(SubscribeStudentToCourse), typeof(StudentCourseSubscriptionState))));
        Assert.NotEmpty(manifestOptions.ProjectorTypes);
        Assert.NotEmpty(manifestOptions.DeciderTypes);
        Assert.Empty(manifestOptions.TypeManifestProviders);
        Assert.NotNull(provider.GetRequiredService<HandlersFactory>());
        Assert.NotNull(provider.GetRequiredService<LRUCache<ProjectionId, Task<Projection?>>>());
        Assert.NotNull(provider.GetRequiredKeyedService<IStorageSerializer>("json"));
    }

    [Fact]
    public void AddTypeManifestAssembly_ShouldRegisterProvidersForAssembly()
    {
        var services = new ServiceCollection();

        _ = services.AddTypeManifestAssembly(typeof(GetActiveCourses).Assembly);

        Assert.Contains(services, static d => d.ServiceType == typeof(ITypeManifestProvider));
    }

    [Fact]
    public void AddTypeManifestAssembly_WhenCalledTwice_ShouldDeduplicateProviders()
    {
        var services = new ServiceCollection();

        _ = services.AddTypeManifestAssembly(typeof(GetActiveCourses).Assembly);
        var countAfterFirst = services.Count(static d => d.ServiceType == typeof(ITypeManifestProvider));
        _ = services.AddTypeManifestAssembly(typeof(GetActiveCourses).Assembly);

        Assert.Equal(countAfterFirst, services.Count(static d => d.ServiceType == typeof(ITypeManifestProvider)));
    }

    [Fact]
    public void AddTypeManifestAssembly_WithEmptyOrUnattributedAssembly_ShouldNotRegisterProviders()
    {
        var services = new ServiceCollection();

        _ = services.AddTypeManifestAssembly([]);
        _ = services.AddTypeManifestAssembly(typeof(IMediator).Assembly);

        Assert.DoesNotContain(services, static d => d.ServiceType == typeof(ITypeManifestProvider));
    }

    [Fact]
    public void AddTypeManifestAssembly_ShouldReturnSameCollection()
    {
        var services = new ServiceCollection();

        var result = services.AddTypeManifestAssembly(typeof(GetActiveCourses).Assembly);

        Assert.Same(services, result);
    }

    sealed class CustomStorageSerializer : IStorageSerializer
    {
        public object Deserialize(Type type, Span<byte> input) => throw new NotSupportedException();

        public Span<byte> Serialize(object input) => throw new NotSupportedException();
    }
}
