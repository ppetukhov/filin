using Microsoft.CodeAnalysis;

namespace Filin.Generators.Tests;

public sealed class EventTypeTagCatalogTests
{
    [Fact]
    public void DuplicateDeclarationsMergeFixedDynamicAndUnknownTags()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("Merged")]
            [EventTag("fixed:one")]
            public sealed class FirstMerged
            {
                [EventTag("dynamic")]
                public Guid Id { get; init; }
            }

            [EventType("Merged")]
            [EventTag("fixed:two")]
            public sealed class SecondMerged
            {
                [EventTag("property:sub")]
                public string? Name { get; init; }
            }

            [EventType("KnownFirst")]
            [EventTag("known:tag")]
            public sealed class KnownFirst
            {
                [EventTag("dynamic")]
                public Guid Id { get; init; }
            }

            [EventType("KnownFirst")]
            public sealed class UnknownSecond
            {
                public Tags GetTags() => default;
            }

            [EventType("UnknownFirst")]
            public sealed class UnknownFirst
            {
                public Tags GetTags() => default;
            }

            [EventType("UnknownFirst")]
            [EventTag("known:tag")]
            public sealed class KnownSecond;
            """;

        var catalog = CreateCatalog(source);

        Assert.True(catalog.CanMatchQueryTagParameter(["Merged"], "fixed"));
        Assert.True(catalog.CanMatchQueryTagParameter(["Merged"], "dynamic"));
        Assert.True(catalog.CanMatchQueryTagParameter(["Merged"], "property:sub"));
        Assert.False(catalog.CanMatchQueryTagParameter(["Merged"], "missing"));

        Assert.True(catalog.CanMatchQueryTag(["Merged"], "fixed:one"));
        Assert.True(catalog.CanMatchQueryTag(["Merged"], "fixed:two"));
        Assert.True(catalog.CanMatchQueryTag(["Merged"], "dynamic:value"));
        Assert.True(catalog.CanMatchQueryTag(["Merged"], "property:sub:value"));
        Assert.False(catalog.CanMatchQueryTag(["Merged"], "dynamic"));
        Assert.False(catalog.CanMatchQueryTag(["Merged"], "missing"));
        Assert.Equal(
            ["dynamic", "fixed", "property", "property:sub"],
            catalog.GetAvailableTagParameters(["Merged"]));
        Assert.Equal(
            ["dynamic:*", "fixed:one", "fixed:two", "property:sub:*"],
            catalog.GetAvailableQueryTags(["Merged"]));

        Assert.True(catalog.CanMatchQueryTag(["KnownFirst"], "anything"));
        Assert.True(catalog.CanMatchQueryTagParameter(["KnownFirst"], "anything"));
        Assert.True(catalog.CanMatchQueryTag(["UnknownFirst"], "anything"));
        Assert.True(catalog.CanMatchQueryTagParameter(["UnknownFirst"], "anything"));
        Assert.True(catalog.CanMatchQueryTag(["Missing"], "anything"));
        Assert.True(catalog.CanMatchQueryTagParameter(["Missing"], "anything"));
        Assert.Empty(catalog.GetAvailableQueryTags(["KnownFirst"]));
        Assert.Empty(catalog.GetAvailableTagParameters(["UnknownFirst"]));
    }

    [Fact]
    public void AvailableTags_AreSortedTruncatedAndIncludeNestedPrefixes()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("Deep")]
            [EventTag("a:b:c")]
            public sealed class Deep;

            [EventType("DeepDynamic")]
            public sealed class DeepDynamic([EventTag("deep:one:two")] Guid Id);

            [EventType("Empty")]
            public sealed class Empty;
            """;

        var catalog = CreateCatalog(source);

        Assert.Equal(["a", "a:b"], catalog.GetAvailableTagParameters(["Deep"]));
        Assert.Equal(["a:b:c"], catalog.GetAvailableQueryTags(["Deep"]));
        Assert.True(catalog.CanMatchQueryTagParameter(["Deep"], "a"));
        Assert.True(catalog.CanMatchQueryTagParameter(["Deep"], "a:b"));
        Assert.False(catalog.CanMatchQueryTagParameter(["Deep"], "a:b:c"));

        Assert.Equal(["deep", "deep:one", "deep:one:two"], catalog.GetAvailableTagParameters(["DeepDynamic"]));
        Assert.Equal(["deep:one:two:*"], catalog.GetAvailableQueryTags(["DeepDynamic"]));
        Assert.True(catalog.CanMatchQueryTagParameter(["DeepDynamic"], "deep:one"));
        Assert.True(catalog.CanMatchQueryTagParameter(["DeepDynamic"], "deep:one:two"));
        Assert.False(catalog.CanMatchQueryTagParameter(["DeepDynamic"], "deep:one:two:extra"));

        Assert.Equal(["a", "a:b"], catalog.GetAvailableTagParameters(["Deep", "DeepDynamic"], maxCount: 2));
        Assert.Equal(["a:b:c"], catalog.GetAvailableQueryTags(["Deep", "DeepDynamic"], maxCount: 1));
        Assert.Equal(["a:b:c", "deep:one:two:*"], catalog.GetAvailableQueryTags(["Deep", "DeepDynamic"]));

        Assert.Empty(catalog.GetAvailableTagParameters(["Empty"]));
        Assert.Empty(catalog.GetAvailableQueryTags(["Empty"]));
        Assert.False(catalog.CanMatchQueryTag(["Empty"], "missing"));
        Assert.False(catalog.CanMatchQueryTagParameter(["Empty"], "missing"));
        Assert.Empty(catalog.GetAvailableTagParameters(["Missing"]));
        Assert.Empty(catalog.GetAvailableQueryTags(["Missing"]));
    }

    [Fact]
    public void VersionedEventTypes_UseCanonicalVersionedNames()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("Versioned", 2)]
            [EventTag("v:int")]
            public sealed class VersionedInt;

            [EventType("VersionedUInt", 3u)]
            [EventTag("v:uint")]
            public sealed class VersionedUInt;
            """;

        var catalog = CreateCatalog(source);

        Assert.Equal(["v:int"], catalog.GetAvailableQueryTags(["Versioned@2"]));
        Assert.Equal(["v:uint"], catalog.GetAvailableQueryTags(["VersionedUInt@3"]));
        Assert.Empty(catalog.GetAvailableQueryTags(["Versioned"]));
        Assert.Empty(catalog.GetAvailableQueryTags(["VersionedUInt"]));
        Assert.True(catalog.CanMatchQueryTag(["Versioned@2"], "v:int"));
        Assert.False(catalog.CanMatchQueryTag(["Versioned@2"], "v:uint"));
    }

    [Fact]
    public void VersionSpecifiedWithInvalidValue_FallsBackToVersionZero()
    {
        const string source = """
            using Filin;

            namespace Sample;

            public static class Versions
            {
                public static readonly uint Value = 1;
            }

            [EventType("NonConstantVersion", Versions.Value)]
            [EventTag("v1")]
            public sealed class NonConstantVersion;

            [EventType("NegativeVersion", -1)]
            [EventTag("v2")]
            public sealed class NegativeVersion;
            """;

        var compilation = GeneratorHarness.CreateCompilation(source);
        var eventTypeAttribute = compilation.GetTypeByMetadataName("Filin.EventTypeAttribute")
            ?? throw new InvalidOperationException("EventTypeAttribute was not found.");
        var eventTagAttribute = compilation.GetTypeByMetadataName("Filin.EventTagAttribute")
            ?? throw new InvalidOperationException("EventTagAttribute was not found.");
        var catalog = EventTypeTagCatalog.Create(compilation, eventTypeAttribute, eventTagAttribute);

        Assert.Empty(catalog.GetAvailableQueryTags(["Missing"]));
        _ = catalog.GetAvailableQueryTags(["NonConstantVersion"]);
        _ = catalog.GetAvailableQueryTags(["NegativeVersion"]);
    }

    [Fact]
    public void HasUnknownTags_OnlyTreatsVisibleInstanceGetTagsAsUnknown()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("Explicit")]
            [EventTag("fixed:x")]
            public sealed class ExplicitEvent : IWithQueryTags
            {
                Tags IWithQueryTags.GetTags() => [];
            }

            public class BasePublicTags
            {
                public Tags GetTags() => default;
            }

            [EventType("InheritedPublic")]
            [EventTag("fixed:x")]
            public sealed class InheritedPublicEvent : BasePublicTags;

            public class BaseStaticTags
            {
                public static Tags GetTags() => default;
            }

            [EventType("InheritedStatic")]
            [EventTag("fixed:x")]
            public sealed class InheritedStaticEvent : BaseStaticTags;

            public class BasePrivateTags
            {
                private Tags GetTags() => default;
            }

            [EventType("InheritedPrivate")]
            [EventTag("fixed:x")]
            public sealed class InheritedPrivateEvent : BasePrivateTags;

            public abstract class BaseAbstractTags
            {
                public abstract Tags GetTags();
            }

            [EventType("InheritedAbstract")]
            [EventTag("fixed:x")]
            public abstract class InheritedAbstractEvent : BaseAbstractTags;

            [EventType("Parameterized")]
            [EventTag("fixed:x")]
            public sealed class ParameterizedEvent
            {
                public Tags GetTags(int value) => default;
            }
            """;

        var catalog = CreateCatalog(source);

        Assert.Empty(catalog.GetAvailableQueryTags(["Explicit"]));
        Assert.Empty(catalog.GetAvailableQueryTags(["InheritedPublic"]));
        Assert.True(catalog.CanMatchQueryTag(["Explicit"], "anything"));
        Assert.True(catalog.CanMatchQueryTag(["InheritedPublic"], "anything"));

        Assert.Equal(["fixed:x"], catalog.GetAvailableQueryTags(["InheritedStatic"]));
        Assert.Equal(["fixed:x"], catalog.GetAvailableQueryTags(["InheritedPrivate"]));
        Assert.Equal(["fixed:x"], catalog.GetAvailableQueryTags(["InheritedAbstract"]));
        Assert.Equal(["fixed:x"], catalog.GetAvailableQueryTags(["Parameterized"]));
        Assert.False(catalog.CanMatchQueryTag(["InheritedStatic"], "missing"));
        Assert.False(catalog.CanMatchQueryTag(["InheritedPrivate"], "missing"));
        Assert.False(catalog.CanMatchQueryTag(["InheritedAbstract"], "missing"));
        Assert.False(catalog.CanMatchQueryTag(["Parameterized"], "missing"));
    }

    [Fact]
    public void CustomEventTypeAttributeVersionTypes_HandleIntAndUnsupportedValues()
    {
        const string source = """
            using System;

            namespace Sample;

            [AttributeUsage(AttributeTargets.Class)]
            public sealed class IntVersionEventTypeAttribute(string eventType, int version) : Attribute;

            [AttributeUsage(AttributeTargets.Class)]
            public sealed class LongVersionEventTypeAttribute(string eventType, long version) : Attribute;

            [IntVersionEventType("IntVersioned", 2)]
            public sealed class IntVersionedEvent;

            [LongVersionEventType("LongVersioned", 3L)]
            public sealed class LongVersionedEvent;
            """;

        var compilation = GeneratorHarness.CreateCompilation(source);

        Assert.Empty(compilation
            .GetDiagnostics(TestContext.Current.CancellationToken)
            .Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));

        var eventTagAttribute = compilation.GetTypeByMetadataName("Filin.EventTagAttribute")
            ?? throw new InvalidOperationException("EventTagAttribute was not found.");
        var intVersionCatalog = EventTypeTagCatalog.Create(
            compilation,
            compilation.GetTypeByMetadataName("Sample.IntVersionEventTypeAttribute")
                ?? throw new InvalidOperationException("IntVersionEventTypeAttribute was not found."),
            eventTagAttribute);
        var longVersionCatalog = EventTypeTagCatalog.Create(
            compilation,
            compilation.GetTypeByMetadataName("Sample.LongVersionEventTypeAttribute")
                ?? throw new InvalidOperationException("LongVersionEventTypeAttribute was not found."),
            eventTagAttribute);

        Assert.False(intVersionCatalog.CanMatchQueryTagParameter(["IntVersioned@2"], "missing"));
        Assert.True(intVersionCatalog.CanMatchQueryTagParameter(["IntVersioned"], "missing"));
        Assert.False(longVersionCatalog.CanMatchQueryTagParameter(["LongVersioned"], "missing"));
        Assert.True(longVersionCatalog.CanMatchQueryTagParameter(["LongVersioned@3"], "missing"));
    }

    static EventTypeTagCatalog CreateCatalog(string source)
    {
        var compilation = GeneratorHarness.CreateCompilation(source);

        Assert.Empty(compilation
            .GetDiagnostics(TestContext.Current.CancellationToken)
            .Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));

        return CreateCatalog(compilation);
    }

    static EventTypeTagCatalog CreateCatalog(Compilation compilation)
    {
        var eventTypeAttribute = compilation.GetTypeByMetadataName("Filin.EventTypeAttribute")
            ?? throw new InvalidOperationException("EventTypeAttribute was not found.");
        var eventTagAttribute = compilation.GetTypeByMetadataName("Filin.EventTagAttribute")
            ?? throw new InvalidOperationException("EventTagAttribute was not found.");

        return EventTypeTagCatalog.Create(compilation, eventTypeAttribute, eventTagAttribute);
    }
}
