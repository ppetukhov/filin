namespace Filin.Generators.Tests;

public sealed class ImplicitUsingsGeneratorTests
{
    [Fact]
    public void GeneratedCode_WithoutImplicitUsings_Compiles()
    {
        const string source = """
            using Filin;

            namespace Sample.WithoutImplicitUsings;

            [EventType("CourseCreated")]
            public sealed partial record CourseCreated([EventTag("course")] System.Guid CourseId);

            [ProjectorId("projector-without-implicit-usings")]
            [QueryEventTypes("CourseCreated")]
            [QueryTagParameters("course")]
            [QueryTags("course:fixed")]
            public sealed partial class Projector : IProjector<ProjectorState>
            {
                public static ProjectorState Project(DcbEventSequenced domainEvent, ProjectorState state) => throw new System.NotImplementedException();
                public static ProjectorState Project(DcbEventSequenced domainEvent) => throw new System.NotImplementedException();
            }

            [Decider]
            public sealed class CourseDecider : IDecider<CreateCourse, ProjectorState>
            {
                public static DecideResult Decide(CreateCourse command, ProjectorState state) => throw new System.NotImplementedException();
                public static DecideResult Decide(CreateCourse command) => throw new System.NotImplementedException();
            }

            public sealed partial record CreateCourse([EventTag("course")] System.Guid CourseId) : ICommand<ProjectorState>;

            public sealed record ProjectorState;
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source, includeImplicitUsings: false);

        Assert.NotEmpty(result.Sources);
    }
}
