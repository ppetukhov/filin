
namespace Filin.Generators.Tests;

public sealed class EventTypeGeneratorTests
{
    [Fact]
    public void EventType_VersionsAndNestedTypes_GeneratesEventTypesAndManifest()
    {
        const string source = """
            using Filin;

            namespace Sample.Events;

            [EventType("CourseCreated")]
            public sealed class CourseCreated;

            [EventType("CourseRenamed", 1)]
            public sealed class CourseRenamed;

            [EventType("CourseScheduled", 2026_02)]
            public sealed class CourseScheduled;

            [EventType("course-reset", 0)]
            public sealed class CourseReset;

            public static class Domain
            {
                internal static class V1
                {
                    [EventType("NestedEvent", 2)]
                    internal sealed record NestedEvent;
                }
            }
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        GeneratorTestHelper.VerifySources(result);
    }

    [Fact]
    public void EventType_WhitespaceAndSpecialCharacters_PreservesInternalWhitespaceAndSkipsInvalidNames()
    {
        const string source = """
            using Filin;

            namespace Sample.Events;

            [EventType("Course Created")]
            public sealed class CourseCreated;

            [EventType("2026-Course.Created")]
            public sealed class SpecialNameEvent;

            [EventType("  TrimmedEvent  ")]
            public sealed class TrimmedEvent;

            [EventType("   ")]
            public sealed class EmptyNameEvent;
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        GeneratorTestHelper.VerifySources(result);
    }

    [Fact]
    public void EventType_SpacesAtAndVersionSuffix_PreservesNamesAndSkipsInvalidSuffix()
    {
        const string source = """
            using Filin;

            namespace Sample.Events;

            [EventType("Course Created")]
            public sealed class CourseCreated;

            [EventType("Course Created", 1)]
            public sealed class CourseCreatedV1;

            [EventType("Known@1", 0)]
            public sealed class KnownWithExplicitVersion;

            [EventType("Known@1")]
            public sealed class KnownWithInvalidVersionSuffix;
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        GeneratorTestHelper.VerifySources(result);
    }

    [Fact]
    public void EventType_DuplicateEventTypeName_UsesSingleGeneratedField()
    {
        const string source = """
            using Filin;

            namespace Sample.Events;

            [EventType("SameEvent")]
            public sealed class FirstEvent;

            [EventType("SameEvent")]
            public sealed class SecondEvent;
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        GeneratorTestHelper.VerifySources(result);
    }

    [Fact]
    public void EventType_NoAttributes_GeneratesNoSources()
    {
        const string source = """
            namespace Sample.Events;

            public sealed class PlainEvent;
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        Assert.Empty(result.Sources);
    }
}
