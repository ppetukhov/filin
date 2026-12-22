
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

    [Fact]
    public void IQuery_WithoutEventTag_GeneratesEmptyGetTagsMethod()
    {
        const string source = """
            using Filin;

            namespace Sample.Tags;

            public sealed partial record GetActiveStudents : IQuery<object>;
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        GeneratorTestHelper.VerifySources(result);
    }

    [Fact]
    public void ICommand_WithoutEventTag_GeneratesEmptyGetTagsMethod()
    {
        const string source = """
            using Filin;

            namespace Sample.Tags;

            public sealed partial record PingCommand : ICommand<object>;
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        GeneratorTestHelper.VerifySources(result);
    }

    [Fact]
    public void IQuery_StructWithoutEventTag_GeneratesEmptyGetTagsMethod()
    {
        const string source = """
            using Filin;

            namespace Sample.Tags;

            public readonly partial struct PingQuery : IQuery<object>;
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        GeneratorTestHelper.VerifySources(result);
    }

    [Fact]
    public void IQuery_RecordStructWithoutEventTag_GeneratesEmptyGetTagsMethod()
    {
        const string source = """
            using Filin;

            namespace Sample.Tags;

            public readonly partial record struct PingRecordQuery : IQuery<object>;
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        GeneratorTestHelper.VerifySources(result);
    }

    [Fact]
    public void ICommand_UserDeclaredGetTags_DoesNotGenerateMethod()
    {
        const string source = """
            using Filin;

            namespace Sample.Tags;

            public sealed partial record CustomCommand([EventTag("course")] Guid CourseId) : ICommand<object>
            {
                public global::Filin.Tags GetTags() => ["custom"];
            }
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        Assert.Empty(result.Sources);
    }

    [Fact]
    public void ICommand_ExplicitInterfaceGetTags_DoesNotGenerateMethod()
    {
        const string source = """
            using Filin;

            namespace Sample.Tags;

            public sealed partial record ExplicitCommand : ICommand<object>
            {
                global::Filin.Tags IWithQueryTags.GetTags() => [];
            }
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        Assert.Empty(result.Sources);
    }

    [Fact]
    public void ICommand_InheritedGetTags_DoesNotGenerateMethod()
    {
        const string source = """
            using Filin;

            namespace Sample.Tags;

            public abstract partial record BaseCommand : ICommand<object>
            {
                public global::Filin.Tags GetTags() => [];
            }

            public sealed partial record DerivedCommand : BaseCommand;
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        Assert.Empty(result.Sources);
    }

    [Fact]
    public void ICommand_PartialBaseWithoutGetTags_GeneratesOnlyOnBase()
    {
        const string source = """
            using Filin;

            namespace Sample.Tags;

            public abstract partial record BaseCommand : ICommand<object>;

            public sealed partial record DerivedCommand : BaseCommand;
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        GeneratorTestHelper.VerifySources(result);
    }

    [Fact]
    public void ICommand_NonPartialWithoutGetTags_ReportsDiagnosticAndDoesNotGenerate()
    {
        const string source = """
            using Filin;

            namespace Sample.Tags;

            public sealed record NonPartialCommand : ICommand<object>;
            """;

        var result = GeneratorHarness.Run(source);

        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal("FILIN001", diagnostic.Id);
        Assert.Empty(result.Sources);
    }
}
