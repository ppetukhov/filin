
namespace Filin.Generators.Tests;

public sealed class EventTagGeneratorTests
{
    [Fact]
    public void EventTag_RecordParameterAndProperty_GeneratesTagExtensions()
    {
        const string source = """
            using Filin;

            namespace Sample.Tags;

            public sealed record CourseCreated([EventTag("course")] Guid CourseId)
            {
                [EventTag("course-name")]
                public required string Name { get; init; }

                public string? Description { get; init; }
            }

            public sealed record StudentRegistered([EventTag("student")] Guid StudentId);
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        GeneratorTestHelper.VerifySources(result);
    }

    [Fact]
    public void EventTag_IWithQueryTags_GeneratesInstanceGetTagsMethod()
    {
        const string source = """
            using Filin;

            namespace Sample.Tags;

            public sealed partial record RegisterStudent(
                [EventTag("student")] Guid StudentId,
                [EventTag("school")] Guid SchoolId) : ICommand<object>;
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        GeneratorTestHelper.VerifySources(result);
    }

    [Fact]
    public void EventTag_MultipleTypeLevelTags_GeneratesSortedTags()
    {
        const string source = """
            using Filin;

            namespace Sample.Tags;

            [EventTag("zebra")]
            [EventTag("alpha")]
            [EventTag("  trimmed  ")]
            public sealed class MultiTagEvent;

            [EventTag("beta")]
            public struct StructTagEvent;
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        GeneratorTestHelper.VerifySources(result);
    }

    [Fact]
    public void EventTag_EmptyAndWhitespace_GeneratesNoSources()
    {
        const string source = """
            using Filin;

            namespace Sample.Tags;

            [EventTag("")]
            [EventTag("   ")]
            public sealed class InvalidTagEvent;
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        Assert.Empty(result.Sources);
    }
}
