namespace Filin.Generators.Tests;

public sealed class GeneratorParserEdgeTests
{
    [Fact]
    public void EventTagOnGetterAccessor_IsIgnored()
    {
        const string source = """
            using Filin;

            namespace Sample;

            public sealed class Holder
            {
                public int Value
                {
                    [EventTag("getter")]
                    get => 1;
                }
            }
            """;

        var result = GeneratorHarness.Run(source);

        Assert.Empty(result.Sources);
    }

    [Fact]
    public void EventTagOnUnsupportedDeclaration_IsIgnored()
    {
        const string source = """
            using Filin;

            namespace Sample;

            public sealed class Holder
            {
                [EventTag("field")]
                public int Value;

                [EventTag("method")]
                public void Run()
                {
                }
            }
            """;

        var result = GeneratorHarness.Run(source);

        Assert.Empty(result.Sources);
    }

    [Fact]
    public void QueryAttributesOnInterface_AreIgnored()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("CourseCreated")]
            [QueryTags("course")]
            [QueryTagParameters("course")]
            public interface IMarker;
            """;

        var result = GeneratorHarness.Run(source);

        Assert.Empty(result.Sources);
    }

    [Fact]
    public void PlainEventTag_EmitsOnlyTagExtensions()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventTag("course")]
            public sealed class CourseCreated;
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        Assert.Equal("TagExtensions.g.cs", Assert.Single(result.Sources).HintName);
    }

    [Fact]
    public void CommandEventTag_EmitsOnlyInstanceTags()
    {
        const string source = """
            using Filin;

            namespace Sample;

            public sealed partial record CreateCourse([EventTag("course")] Guid CourseId) : ICommand<object>;
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        Assert.Equal("Tags.g.cs", Assert.Single(result.Sources).HintName);
    }

    [Fact]
    public void EventTagComparer_HandlesDuplicateTagsMembersAndDifferentTargets()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventTag("same")]
            [EventTag("same")]
            public sealed class DuplicateTags;

            [EventTag("dup")]
            public sealed class FirstType;

            [EventTag("dup")]
            public sealed class SecondType;

            [EventTag("cross")]
            public sealed record MemberAndType([EventTag("cross")] Guid Id)
            {
                [EventTag("cross")]
                public string? Name { get; init; }

                [EventTag("cross")]
                public string? Other { get; init; }
            }
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        Assert.Equal("TagExtensions.g.cs", Assert.Single(result.Sources).HintName);
    }
}
