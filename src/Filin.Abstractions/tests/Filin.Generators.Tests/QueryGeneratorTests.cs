namespace Filin.Generators.Tests;

public sealed class QueryGeneratorTests
{
    [Fact]
    public void Query_EventTypesOnly_GeneratesNonParametrizedQuery()
    {
        const string source = """
            using Filin;

            namespace Sample.Queries;

            [ProjectorId("projector-without-tags")]
            [QueryEventTypes("CourseCreated")]
            [QueryEventTypes("CourseRenamed", "CourseScheduled")]
            [QueryEventTypes(0, "CourseCapacityChanged")]
            [QueryEventTypes(100, "CourseFinished")]
            [QueryEventTypes(-1, "StudentSubscribed")]
            public sealed partial class ProjectorWithoutTags : IProjector<ProjectorState>
            {
                public static ProjectorState Project(DcbEventSequenced domainEvent, ProjectorState state) => throw new NotImplementedException();
                public static ProjectorState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
            }

            public sealed record ProjectorState;
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        GeneratorTestHelper.VerifySources(result);
    }

    [Fact]
    public void Query_EmptyQueryEventTypesOnly_GeneratesWildcardQuery()
    {
        const string source = """
            using Filin;

            namespace Sample.Queries;

            [ProjectorId("projector-wildcard")]
            [QueryEventTypes]
            public sealed partial class ProjectorWithWildcard : IProjector<ProjectorWithWildcardState>
            {
                public static ProjectorWithWildcardState Project(DcbEventSequenced domainEvent, ProjectorWithWildcardState state) => throw new NotImplementedException();
                public static ProjectorWithWildcardState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
            }

            [ProjectorId("projector-explicit-wildcard")]
            [QueryEventTypes(0)]
            public sealed partial class ProjectorWithExplicitWildcard : IProjector<ProjectorWithExplicitWildcardState>
            {
                public static ProjectorWithExplicitWildcardState Project(DcbEventSequenced domainEvent, ProjectorWithExplicitWildcardState state) => throw new NotImplementedException();
                public static ProjectorWithExplicitWildcardState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
            }

            public sealed record ProjectorWithWildcardState;
            public sealed record ProjectorWithExplicitWildcardState;
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        GeneratorTestHelper.VerifySources(result);
    }

    [Fact]
    public void Query_TagsAndEventTypes_GeneratesQueryItems()
    {
        const string source = """
            using Filin;

            namespace Sample.Queries;

            [ProjectorId("projector-with-tags")]
            [QueryEventTypes("CourseCreated")]
            [QueryTags("course:fixed", "tenant:acme")]
            [QueryEventTypes(1, "CourseRenamed")]
            [QueryTags(1, "course:fixed")]
            [QueryTags(2, "student:fixed")]
            public sealed partial class ProjectorWithTags : IProjector<ProjectorWithTagsState>
            {
                public static ProjectorWithTagsState Project(DcbEventSequenced domainEvent, ProjectorWithTagsState state) => throw new NotImplementedException();
                public static ProjectorWithTagsState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
            }

            public sealed record ProjectorWithTagsState;
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        GeneratorTestHelper.VerifySources(result);
    }

    [Fact]
    public void Query_TagParameters_GeneratesParametrizedQuery()
    {
        const string source = """
            using Filin;

            namespace Sample.Queries;

            [ProjectorId("projector-with-query-tag-parameters")]
            [QueryEventTypes("CourseCreated")]
            [QueryTagParameters(0, "course", "teacher")]
            [QueryEventTypes(1, "CourseRenamed", "CourseCapacityChanged", "CourseScheduled")]
            [QueryTagParameters(1, "course")]
            [QueryEventTypes(2, "CourseStarted", "StudentSubscribed", "CourseFinished")]
            [QueryTagParameters(2, "course", "student")]
            [QueryEventTypes(10, "CoursesPaused", "CoursesResumed")]
            public sealed partial class ProjectorWithTagParameters : IProjector<ProjectorWithTagParametersState>
            {
                public static ProjectorWithTagParametersState Project(DcbEventSequenced domainEvent, ProjectorWithTagParametersState state) => throw new NotImplementedException();
                public static ProjectorWithTagParametersState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
            }

            public sealed record ProjectorWithTagParametersState;
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        GeneratorTestHelper.VerifySources(result);
    }

    [Fact]
    public void Query_TagParametersWithFrom_GeneratesMappedTags()
    {
        const string source = """
            using Filin;

            namespace Sample.Queries;

            [ProjectorId("projector-with-from")]
            [QueryEventTypes("BikeRented")]
            [QueryTagParameters("bike", "member", From = "old-bike")]
            public sealed partial class ProjectorWithFrom : IProjector<ProjectorWithFromState>
            {
                public static ProjectorWithFromState Project(DcbEventSequenced domainEvent, ProjectorWithFromState state) => throw new NotImplementedException();
                public static ProjectorWithFromState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
            }

            [ProjectorId("projector-with-from-and-direct")]
            [QueryEventTypes(0, "BikeRented")]
            [QueryTagParameters(0, "bike")]
            [QueryEventTypes(1, "LegacyBikeRented")]
            [QueryTagParameters(1, "bike", From = "old-bike")]
            public sealed partial class ProjectorWithFromAndDirect : IProjector<ProjectorWithFromAndDirectState>
            {
                public static ProjectorWithFromAndDirectState Project(DcbEventSequenced domainEvent, ProjectorWithFromAndDirectState state) => throw new NotImplementedException();
                public static ProjectorWithFromAndDirectState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
            }

            public sealed record ProjectorWithFromState;
            public sealed record ProjectorWithFromAndDirectState;
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        GeneratorTestHelper.VerifySources(result);
    }

    [Fact]
    public void Query_WhitespaceAndEmptyValues_TrimsAndIgnoresValues()
    {
        const string source = """
            using Filin;

            namespace Sample.Queries;

            [ProjectorId("projector-with-whitespace")]
            [QueryEventTypes("  TrimmedEvent  ", "   ")]
            [QueryTagParameters(0, "  course  ", "  ", From = "   ")]
            [QueryTags(1, "  fixed:value  ", "")]
            public sealed partial class ProjectorWithWhitespace : IProjector<ProjectorWithWhitespaceState>
            {
                public static ProjectorWithWhitespaceState Project(DcbEventSequenced domainEvent, ProjectorWithWhitespaceState state) => throw new NotImplementedException();
                public static ProjectorWithWhitespaceState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
            }

            public sealed record ProjectorWithWhitespaceState;
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        GeneratorTestHelper.VerifySources(result);
    }

    [Fact]
    public void Query_InvalidValuesOnly_GeneratesNoSources()
    {
        const string source = """
            using Filin;

            namespace Sample.Queries;

            [QueryEventTypes("   ")]
            [QueryTags("")]
            [QueryTagParameters("  ")]
            public sealed partial class InvalidQueryProjector;
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        Assert.Empty(result.Sources);
    }

    [Fact]
    public void Query_NoAttributes_GeneratesNoSources()
    {
        const string source = """
            namespace Sample.Queries;

            public sealed partial class PlainProjector;
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        Assert.Empty(result.Sources);
    }
}
