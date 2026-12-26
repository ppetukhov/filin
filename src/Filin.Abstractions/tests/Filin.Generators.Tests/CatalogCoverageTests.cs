using System.Reflection;

using Microsoft.CodeAnalysis;

namespace Filin.Generators.Tests;

public sealed class CatalogCoverageTests
{
    [Fact]
    public void EventTypeCatalog_FindsSimilarAndComputesEmptyDistance()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("A")]
            public sealed class EventA;

            [EventType("Foo")]
            public sealed class FooV0;

            [EventType("Foo", 1)]
            public sealed class FooV1;

            [EventType("Foo", 2)]
            public sealed class FooV2;

            [EventType("OrderCreated")]
            public sealed class OrderCreated;
            """;

        var compilation = GeneratorHarness.CreateCompilation(source);
        var eventTypeAttribute = GetType(compilation, "Filin.EventTypeAttribute");
        var catalog = EventTypeCatalog.Create(compilation, eventTypeAttribute);

        Assert.Equal(["A"], catalog.FindSimilar(string.Empty));
        Assert.Equal(["Foo@1", "Foo@2"], catalog.FindVersions("Foo"));
        Assert.Equal(["Foo", "Foo@2"], catalog.FindVersions("Foo@1"));
        Assert.Empty(catalog.FindSuggestions("Foo@1", maxCount: 0));

        var method = typeof(EventTypeCatalog).GetMethod("GetLevenshteinDistance", BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException("GetLevenshteinDistance was not found.");
        object?[] leftEmpty = ["abc", string.Empty];
        object?[] rightEmpty = [string.Empty, "abc"];
        object?[] oneSubstitution = ["abc", "abd"];

        Assert.Equal(3, (int)method.Invoke(null, leftEmpty)!);
        Assert.Equal(3, (int)method.Invoke(null, rightEmpty)!);
        Assert.Equal(1, (int)method.Invoke(null, oneSubstitution)!);
    }

    [Fact]
    public void EventTypeDuplicateCatalog_HandlesMissingLocationsAndVersionOverflow()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("Duplicate")]
            public sealed class FirstDuplicate;

            [EventType("Duplicate")]
            public sealed class SecondDuplicate;

            [EventType("Versioned", 1)]
            public sealed class VersionedV1;

            [EventType("Versioned", 2)]
            public sealed class VersionedV2;

            [EventType("MaxVersion", 4294967295)]
            public sealed class MaxVersionEvent;
            """;

        var compilation = GeneratorHarness.CreateCompilation(source);
        var eventTypeAttribute = GetType(compilation, "Filin.EventTypeAttribute");
        var catalog = EventTypeDuplicateCatalog.Create(compilation, eventTypeAttribute);
        var firstDuplicate = GetType(compilation, "Sample.FirstDuplicate");
        var secondDuplicate = GetType(compilation, "Sample.SecondDuplicate");
        var versionedV1 = GetType(compilation, "Sample.VersionedV1");
        var maxVersionEvent = GetType(compilation, "Sample.MaxVersionEvent");

        Assert.True(catalog.HasDuplicate("Duplicate"));
        Assert.False(catalog.HasDuplicate("Versioned"));
        Assert.False(catalog.HasDuplicate("Missing"));
        Assert.Null(catalog.FindOtherDeclarationLocation("Missing", maxVersionEvent));

        var otherLocation = catalog.FindOtherDeclarationLocation("Duplicate", firstDuplicate);
        Assert.NotNull(otherLocation);
        Assert.True(otherLocation.IsInSource);

        var reverseLocation = catalog.FindOtherDeclarationLocation("Duplicate", secondDuplicate);
        Assert.NotNull(reverseLocation);
        Assert.True(reverseLocation.IsInSource);
        Assert.Null(catalog.FindOtherDeclarationLocation("Versioned@1", versionedV1));
        Assert.Null(catalog.FindOtherDeclarationLocation("Versioned", maxVersionEvent));

        Assert.Equal(3u, catalog.FindNextVersion("Versioned", 0));
        Assert.Equal(4u, catalog.FindNextVersion("Versioned", 0, new HashSet<uint> { 3 }));
        Assert.Null(catalog.FindNextVersion("Versioned", uint.MaxValue));
        Assert.Equal(uint.MaxValue, catalog.FindNextVersion("Versioned", uint.MaxValue - 1));
        Assert.Null(catalog.FindNextVersion("Unknown", uint.MaxValue - 1, new HashSet<uint> { uint.MaxValue }));
        Assert.Equal(1u, catalog.FindNextVersion("Unknown", 0));
    }

    [Fact]
    public void CommandQueryReferenceIndex_IndexesReferencedCommandsWithComputedGetTags()
    {
        const string referencedSource = """
            using System;
            using System.CodeDom.Compiler;

            using Filin;

            namespace Contracts;

            public sealed record StateA;

            [EventTag("type-tag")]
            public sealed class AlphaCommand : ICommand<StateA>
            {
                [EventTag("prop")]
                public Guid Id { get; init; }

                [EventTag("prop")]
                [EventTag("  ")]
                public Guid Other { get; init; }

                [GeneratedCode("Filin.Generators", "1.0")]
                public Tags GetTags() => default;
            }

            public sealed class BetaCommand([EventTag("param")] Guid Id) : ICommand<StateA>
            {
                [EventTag(" prop ")]
                public Guid Another { get; init; }

                [GeneratedCode("Filin.Generators", "1.0")]
                public Tags GetTags() => default;
            }

            public sealed class BothCommand : ICommand<StateA>, IQuery<StateA>
            {
                [EventTag("both")]
                public Guid Id { get; init; }

                [GeneratedCode("Filin.Generators", "1.0")]
                public Tags GetTags() => default;
            }

            public sealed class ExplicitTagsCommand : ICommand<StateA>
            {
                [EventTag("explicit")]
                public Guid Id { get; init; }

                Tags IWithQueryTags.GetTags() => default;
            }

            public sealed class UserTagsCommand : ICommand<StateA>
            {
                [EventTag("user")]
                public Guid Id { get; init; }

                public Tags GetTags() => default;
            }

            public sealed class TaglessCommand : ICommand<StateA>
            {
                [GeneratedCode("Filin.Generators", "1.0")]
                public Tags GetTags() => default;
            }

            public sealed class GenericCommand<T> : ICommand<StateA>
            {
                [EventTag("generic")]
                public Guid Id { get; init; }

                [GeneratedCode("Filin.Generators", "1.0")]
                public Tags GetTags() => default;
            }
            """;
        const string source = """
            namespace Sample;

            public sealed class Host;
            """;

        var reference = QueryTagTestHelper.CreateReference(referencedSource, "Contracts");
        var compilation = GeneratorHarness.CreateCompilation(source).AddReferences(reference);
        var index = CommandQueryReferenceIndex.Create(
            compilation,
            GetType(compilation, "Filin.ICommand`1"),
            GetType(compilation, "Filin.IQuery`1"),
            GetType(compilation, "Filin.EventTagAttribute"),
            GetType(compilation, "System.CodeDom.Compiler.GeneratedCodeAttribute"));
        var stateType = GetType(compilation, "Contracts.StateA");

        Assert.True(index.TryGetCommands(stateType, out var commands));
        Assert.Equal(
            ["Contracts.AlphaCommand", "Contracts.BetaCommand", "Contracts.BothCommand"],
            commands.Select(static command => command.Type.ToDisplayString()));
        Assert.Equal(["type-tag", "prop"], commands[0].Tags.Select(static tag => tag.Tag));
        Assert.Equal([false, true], commands[0].Tags.Select(static tag => tag.IsDynamic));
        Assert.Equal(
            ["param", "prop"],
            commands[1].Tags.Select(static tag => tag.Tag).OrderBy(static tag => tag, StringComparer.Ordinal));
        Assert.Equal(["both"], commands[2].Tags.Select(static tag => tag.Tag));
        Assert.False(index.TryGetCommands(GetType(compilation, "Sample.Host"), out _));
    }

    static INamedTypeSymbol GetType(Compilation compilation, string metadataName) =>
        compilation.GetTypeByMetadataName(metadataName)
        ?? throw new InvalidOperationException($"Type '{metadataName}' was not found.");
}
