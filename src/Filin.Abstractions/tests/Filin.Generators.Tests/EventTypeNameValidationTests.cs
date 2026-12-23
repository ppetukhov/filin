namespace Filin.Generators.Tests;

public sealed class EventTypeNameValidationTests
{
    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData(" Foo", false)]
    [InlineData("Foo ", false)]
    [InlineData("Foo Bar", false)]
    [InlineData("Foo\tBar", false)]
    [InlineData("Foo", true)]
    [InlineData("Foo@1", true)]
    public void IsValid_RejectsEmptyAndWhitespaceNames(string? eventTypeName, bool expected)
    {
        Assert.Equal(expected, EventTypeNameValidation.IsValid(eventTypeName));
    }

    [Theory]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("   ", "")]
    [InlineData(" Foo ", "Foo")]
    [InlineData("Known Event", "KnownEvent")]
    [InlineData("Known", "Known")]
    public void RemoveWhitespace_RemovesAllWhitespaceCharacters(string? eventTypeName, string expected)
    {
        Assert.Equal(expected, EventTypeNameValidation.RemoveWhitespace(eventTypeName));
    }
}
