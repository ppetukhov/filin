using Microsoft.CodeAnalysis;

namespace Filin.Generators.Tests;

public sealed class EventTypeCatalogTests
{
    [Theory]
    [InlineData("Foo", "Foo")]
    [InlineData("Foo@0", "Foo")]
    [InlineData("Foo@12", "Foo")]
    [InlineData("Foo@abc", "Foo@abc")]
    [InlineData("Foo@", "Foo@")]
    [InlineData("@1", "@1")]
    [InlineData("Foo@4294967296", "Foo@4294967296")]
    public void GetBaseName_ParsesOnlyValidUnsignedVersionSuffix(string eventType, string expected)
    {
        Assert.Equal(expected, EventTypeCatalog.GetBaseName(eventType));
    }

    [Fact]
    public void Create_NoEvents_ReturnsEmptySuggestions()
    {
        const string source = """
            namespace Sample;

            public sealed class Projector;
            """;

        var compilation = GeneratorHarness.CreateCompilation(source);

        Assert.Empty(compilation.GetDiagnostics(TestContext.Current.CancellationToken).Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));

        var eventTypeAttribute = compilation.GetTypeByMetadataName("Filin.EventTypeAttribute")
            ?? throw new InvalidOperationException("EventTypeAttribute was not found.");
        var catalog = EventTypeCatalog.Create(compilation, eventTypeAttribute);

        Assert.Empty(catalog.FindVersions("Missing"));
        Assert.Empty(catalog.FindSimilar("Missing"));
    }

    [Fact]
    public void Create_IgnoresEmptyNamesAndDeduplicatesTrimmedCanonicalNames()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("   ")]
            public sealed class EmptyNameEvent;

            [EventType("SameEvent")]
            public sealed class FirstEvent;

            [EventType(" SameEvent ")]
            public sealed class SecondEvent;
            """;

        var compilation = GeneratorHarness.CreateCompilation(source);

        Assert.Empty(compilation.GetDiagnostics(TestContext.Current.CancellationToken).Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));

        var eventTypeAttribute = compilation.GetTypeByMetadataName("Filin.EventTypeAttribute")
            ?? throw new InvalidOperationException("EventTypeAttribute was not found.");
        var catalog = EventTypeCatalog.Create(compilation, eventTypeAttribute);

        Assert.True(catalog.Contains("SameEvent"));
        Assert.False(catalog.Contains(string.Empty));
        Assert.False(catalog.Contains("   "));
    }
}
