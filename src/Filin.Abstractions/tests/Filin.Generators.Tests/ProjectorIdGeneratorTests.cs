namespace Filin.Generators.Tests;

public sealed class ProjectorIdGeneratorTests
{
    [Fact]
    public void ProjectorId_VersionsAndNestedTypes_GeneratesPropertiesAndManifest()
    {
        const string source = """
            using Filin;

            namespace Sample.Projectors;

            [Projector("some-projector")]
            public sealed partial class SomeProjector : IProjector<SomeState>
            {
                public static ProjectionId GetProjectionId(Tags tags) => throw new NotImplementedException();
                public static DcbQuery GetQuery(Tags tags) => throw new NotImplementedException();
                public static SomeState Project(DcbEventSequenced domainEvent, SomeState state) => throw new NotImplementedException();
                public static SomeState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
            }

            [Projector("some-projector-with-default-version", 0)]
            public sealed partial class SomeProjectorWithDefaultVersion : IProjector<SomeDefaultVersionState>
            {
                public static ProjectionId GetProjectionId(Tags tags) => throw new NotImplementedException();
                public static DcbQuery GetQuery(Tags tags) => throw new NotImplementedException();
                public static SomeDefaultVersionState Project(DcbEventSequenced domainEvent, SomeDefaultVersionState state) => throw new NotImplementedException();
                public static SomeDefaultVersionState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
            }

            [Projector("  some-projector-trimmed  ", 7, InMemoryOnly = true)]
            public sealed partial class SomeProjectorTrimmed : IProjector<SomeTrimmedState>
            {
                public static ProjectionId GetProjectionId(Tags tags) => throw new NotImplementedException();
                public static DcbQuery GetQuery(Tags tags) => throw new NotImplementedException();
                public static SomeTrimmedState Project(DcbEventSequenced domainEvent, SomeTrimmedState state) => throw new NotImplementedException();
                public static SomeTrimmedState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
            }

            [Projector("some-projector", 2025_05)]
            public sealed partial record SomeProjectorV2025_05 : IProjector<SomeV2025_05State>
            {
                public static ProjectionId GetProjectionId(Tags tags) => throw new NotImplementedException();
                public static DcbQuery GetQuery(Tags tags) => throw new NotImplementedException();
                public static SomeV2025_05State Project(DcbEventSequenced domainEvent, SomeV2025_05State state) => throw new NotImplementedException();
                public static SomeV2025_05State Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
            }

            public static partial class Domain
            {
                internal static partial class V0
                {
                    [Projector("some-nested-projector")]
                    internal sealed partial record SomeNestedProjector : IProjector<SomeNestedState>
                    {
                        public static ProjectionId GetProjectionId(Tags tags) => throw new NotImplementedException();
                        public static DcbQuery GetQuery(Tags tags) => throw new NotImplementedException();
                        public static SomeNestedState Project(DcbEventSequenced domainEvent, SomeNestedState state) => throw new NotImplementedException();
                        public static SomeNestedState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
                    }
                }
            }

            public sealed record SomeState;
            public sealed record SomeDefaultVersionState;
            public sealed record SomeTrimmedState;
            public sealed record SomeV2025_05State;
            public sealed record SomeNestedState;
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        GeneratorTestHelper.VerifySources(result);
    }

    [Fact]
    public void ProjectorId_NonProjectorType_GeneratesNoSources()
    {
        const string source = """
            using Filin;

            namespace Sample.Projectors;

            [Projector("not-a-projector")]
            public sealed class NotAProjector;
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        Assert.Empty(result.Diagnostics);
        Assert.Empty(result.Sources);
    }

    [Fact]
    public void ProjectorId_EmptyName_GeneratesNoSources()
    {
        const string source = """
            using Filin;

            namespace Sample.Projectors;

            [Projector("   ")]
            public sealed partial class EmptyNameProjector : IProjector<EmptyNameState>
            {
                public static ProjectorId ProjectorId => new("manual");
                public static bool InMemoryOnly => false;
                public static ProjectionId GetProjectionId(Tags tags) => throw new NotImplementedException();
                public static DcbQuery GetQuery(Tags tags) => throw new NotImplementedException();
                public static EmptyNameState Project(DcbEventSequenced domainEvent, EmptyNameState state) => throw new NotImplementedException();
                public static EmptyNameState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
            }

            public sealed record EmptyNameState;
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        Assert.Empty(result.Sources);
    }
}
