
namespace Filin.Generators.Tests;

public sealed class DeciderGeneratorTests
{
    [Fact]
    public void Decider_ValidDecider_GeneratesManifestProvider()
    {
        const string source = """
            using Filin;

            namespace Sample.Deciders;

            [Decider]
            public sealed class CreateCourseDecider : IDecider<CreateCourse, ActiveCourses>
            {
                public static DecideResult Decide(CreateCourse command, ActiveCourses state) => throw new NotImplementedException();
                public static DecideResult Decide(CreateCourse command) => throw new NotImplementedException();
            }

            public sealed class CreateCourse : ICommand<ActiveCourses>
            {
                public Tags GetTags() => ["course:123"];
            }

            public sealed class ActiveCourses;
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        GeneratorTestHelper.VerifySources(result);
    }

    [Fact]
    public void Decider_TypeWithoutDeciderInterface_GeneratesNoSources()
    {
        const string source = """
            using Filin;

            namespace Sample.Deciders;

            [Decider]
            public sealed class NotADecider;
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        Assert.Empty(result.Sources);
    }
}
