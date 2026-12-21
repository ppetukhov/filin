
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
}
