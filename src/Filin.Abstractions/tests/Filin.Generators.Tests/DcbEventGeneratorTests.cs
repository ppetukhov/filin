
namespace Filin.Generators.Tests;

public sealed class DcbEventGeneratorTests
{
    [Fact]
    public void DcbEvent_EventWithTagsAndCommand_GeneratesToDcbEventOverloads()
    {
        const string source = """
            using Filin;

            namespace Sample.Dcb;

            [EventType("BikeRented")]
            public sealed partial record BikeRented(
                [EventTag("bike")] Guid BikeId,
                [EventTag("member")] Guid MemberId);

            public sealed partial record RentBike([EventTag("bike")] Guid BikeId) : ICommand<object>;
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        GeneratorTestHelper.VerifySources(result);
    }

    [Fact]
    public void DcbEvent_EventWithoutTags_GeneratesTagsPassthrough()
    {
        const string source = """
            using Filin;

            namespace Sample.Dcb;

            [EventType("Ping")]
            public sealed record Ping;
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        GeneratorTestHelper.VerifySources(result);
    }

    [Fact]
    public void DcbEvent_EventWithManualGetTagsAndNoEventTag_GeneratesMergedTags()
    {
        const string source = """
            using Filin;

            namespace Sample.Dcb;

            [EventType("OrderPlaced")]
            public sealed record OrderPlaced
            {
                public global::Filin.Tags GetTags() => ["order:1"];
            }
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        GeneratorTestHelper.VerifySources(result);
    }

    [Fact]
    public void DcbEvent_EventWithEventTagAndManualGetTags_SkipsTagExtensions()
    {
        const string source = """
            using Filin;

            namespace Sample.Dcb;

            [EventType("BikeRented")]
            public sealed record BikeRented([EventTag("bike")] Guid BikeId)
            {
                public global::Filin.Tags GetTags() => ["custom"];
            }
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        GeneratorTestHelper.VerifySources(result);
    }
}
