namespace Filin.Generators.Tests;

public sealed class EventTypeNameValidationEdgeTests
{
    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("A", false)]
    [InlineData("@", false)]
    [InlineData("@1", true)]
    [InlineData("Foo@1", true)]
    public void HasVersionSuffix_HandlesShortAndNullNames(string? name, bool expected)
    {
        Assert.Equal(expected, EventTypeNameValidation.HasVersionSuffix(name));
    }
}
