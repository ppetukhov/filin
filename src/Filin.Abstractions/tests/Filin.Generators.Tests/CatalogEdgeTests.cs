using System.Reflection;

using Microsoft.CodeAnalysis;

namespace Filin.Generators.Tests;

public sealed class CatalogEdgeTests
{
    [Fact]
    public void EventTypeCatalog_FindsVersionsSimilarNamesAndSuggestions()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("A")]
            public sealed class EventA;

            [EventType("Foo")]
            public sealed class FooV0;

            [EventType("Foo", 2)]
            public sealed class FooV2;

            [EventType("Foo", 1)]
            public sealed class FooV1;

            [EventType("OrderCreated")]
            public sealed class OrderCreated;
            """;

        var compilation = GeneratorHarness.CreateCompilation(source);
        var eventTypeAttribute = GetType(compilation, "Filin.EventTypeAttribute");
        var catalog = EventTypeCatalog.Create(compilation, eventTypeAttribute);

        Assert.Equal(["Foo@1", "Foo@2"], catalog.FindVersions("Foo").ToArray());
        Assert.Equal(["Foo", "Foo@2"], catalog.FindVersions("Foo@1").ToArray());
        Assert.Empty(catalog.FindVersions("Missing"));

        Assert.Equal(["A"], catalog.FindSimilar(string.Empty).ToArray());
        Assert.Empty(catalog.FindSimilar("OrderCreated", maxCount: 0));
        Assert.Contains("Foo", catalog.FindSimilar("Fop").Select(static item => item));

        var suggestions = catalog.FindSuggestions("Foo@1");
        Assert.Equal(["Foo", "Foo@2"], suggestions.Take(2).Select(static item => item.CanonicalName).ToArray());
        Assert.Empty(catalog.FindSuggestions("Foo@1", maxCount: 0));
        Assert.Contains("Foo", catalog.FindSuggestions("Fop").Select(static item => item.CanonicalName));
    }

    [Fact]
    public void EventTypeCatalog_LevenshteinDistance_HandlesEmptyInputs()
    {
        var method = typeof(EventTypeCatalog).GetMethod(
            "GetLevenshteinDistance",
            BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException("GetLevenshteinDistance was not found.");

        Assert.Equal(3, (int)method.Invoke(null, new object?[] { "abc", string.Empty })!);
        Assert.Equal(3, (int)method.Invoke(null, new object?[] { string.Empty, "abc" })!);
        Assert.Equal(1, (int)method.Invoke(null, new object?[] { "abc", "abd" })!);
    }

    [Fact]
    public void EventTypeDuplicateCatalog_HandlesMissingNamesAndVersionOverflow()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("Versioned", 4294967295)]
            public sealed class MaxVersionEvent;

            [EventType("Other")]
            public sealed class OtherEvent;
            """;

        var compilation = GeneratorHarness.CreateCompilation(source);
        var eventTypeAttribute = GetType(compilation, "Filin.EventTypeAttribute");
        var catalog = EventTypeDuplicateCatalog.Create(compilation, eventTypeAttribute);
        var otherType = compilation.GetTypeByMetadataName("Sample.OtherEvent")
            ?? throw new InvalidOperationException("OtherEvent was not found.");

        Assert.Null(catalog.FindOtherDeclarationLocation("Missing", otherType));
        Assert.Null(catalog.FindOtherDeclarationLocation("Other", otherType));
        Assert.False(catalog.HasDuplicate("Other"));

        Assert.Null(catalog.FindNextVersion("Versioned", uint.MaxValue));
        Assert.Null(catalog.FindNextVersion("Versioned", uint.MaxValue - 1));
        Assert.Equal(1u, catalog.FindNextVersion("Other", 0));
        Assert.Equal(3u, catalog.FindNextVersion("Unknown", 1, new HashSet<uint> { 2 }));
        Assert.Null(catalog.FindNextVersion("Unknown", uint.MaxValue - 1, new HashSet<uint> { uint.MaxValue }));
    }

    [Fact]
    public void CommandQueryReferenceIndex_IndexesReferencedCommandsAndQueries()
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

            public sealed class GeneratedTagsCommand : ICommand<StateA>
            {
                [EventTag("generated")]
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
        var commandInterface = GetType(compilation, "Filin.ICommand`1");
        var queryInterface = GetType(compilation, "Filin.IQuery`1");
        var eventTagAttribute = GetType(compilation, "Filin.EventTagAttribute");
        var generatedCodeAttribute = GetType(compilation, "System.CodeDom.Compiler.GeneratedCodeAttribute");
        var stateType = GetType(compilation, "Contracts.StateA");

        var index = CommandQueryReferenceIndex.Create(
            compilation,
            commandInterface,
            queryInterface,
            eventTagAttribute,
            generatedCodeAttribute);

        Assert.True(index.TryGetCommands(stateType, out var commands));
        Assert.Equal(
            ["Contracts.AlphaCommand", "Contracts.BetaCommand", "Contracts.BothCommand", "Contracts.GeneratedTagsCommand"],
            commands.Select(static command => command.Type.ToDisplayString()).ToArray());
        Assert.Equal(["type-tag", "prop"], commands[0].Tags.Select(static tag => tag.Tag).ToArray());
        Assert.Equal([false, true], commands[0].Tags.Select(static tag => tag.IsDynamic).ToArray());
        Assert.Equal(
            ["param", "prop"],
            commands[1].Tags.Select(static tag => tag.Tag).OrderBy(static tag => tag, StringComparer.Ordinal).ToArray());
        Assert.Equal(["both"], commands[2].Tags.Select(static tag => tag.Tag).ToArray());
        Assert.Equal(["generated"], commands[3].Tags.Select(static tag => tag.Tag).ToArray());

        var unknownState = GetType(compilation, "Sample.Host");
        Assert.False(index.TryGetCommands(unknownState, out _));
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("A", false)]
    [InlineData("@", false)]
    [InlineData("@1", true)]
    [InlineData("Foo@1", true)]
    public void HasVersionSuffix_HandlesShortAndNullNames(string? name, bool expected)
    {
        Assert.Equal(expected, EventTypeNameValidation.HasVersionSuffix(name));
    }

    static INamedTypeSymbol GetType(Compilation compilation, string metadataName) =>
        compilation.GetTypeByMetadataName(metadataName)
        ?? throw new InvalidOperationException($"Type '{metadataName}' was not found.");
}
