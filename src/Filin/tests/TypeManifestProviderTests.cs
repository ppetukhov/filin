using Filin.Configuration;

namespace Filin.Tests;

public class TypeManifestProviderTests
{
    [Fact]
    public void PostConfigure_ShouldClearTypeManifestProviders()
    {
        // Arrange
        var provider = new TypeManifestProvider([]);
        var options = new TypeManifestOptions();
        options.TypeManifestProviders.Add(new DummyTypeManifestProvider());

        // Act
        provider.PostConfigure(name: null, options: options);

        // Assert
        Assert.Empty(options.TypeManifestProviders);
    }

    [Fact]
    public void Configure_ShouldInvokeEachProviderTypeOnlyOnce()
    {
        var calls = new List<string>();
        var first = new FirstManifestProvider(calls);
        var duplicate = new FirstManifestProvider(calls);
        var second = new SecondManifestProvider(calls);
        var provider = new TypeManifestProvider([first, duplicate, second]);
        var options = new TypeManifestOptions();

        provider.Configure(options);

        Assert.Equal(["first", "second"], calls);
    }

    [Fact]
    public void Configure_WhenNoProviders_ShouldNotThrow()
    {
        var provider = new TypeManifestProvider([]);
        var options = new TypeManifestOptions();

        provider.Configure(options);

        Assert.Empty(options.ProjectorTypes);
        Assert.Empty(options.DeciderTypes);
    }

    sealed class DummyTypeManifestProvider : ITypeManifestProvider
    {
        public void Configure(TypeManifestOptions options) { }
    }

    sealed class FirstManifestProvider(List<string> calls) : ITypeManifestProvider
    {
        public void Configure(TypeManifestOptions options) => calls.Add("first");
    }

    sealed class SecondManifestProvider(List<string> calls) : ITypeManifestProvider
    {
        public void Configure(TypeManifestOptions options) => calls.Add("second");
    }
}
