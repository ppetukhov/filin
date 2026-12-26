namespace Filin.Generators.Tests;

public sealed class TagNameValidationTests
{
    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData("   \u00A0", false)]
    [InlineData(" Foo", false)]
    [InlineData("Foo ", false)]
    [InlineData(" Foo Bar ", false)]
    [InlineData("\u00A0Foo", false)]
    [InlineData("Foo\u00A0", false)]
    [InlineData("Foo Bar", true)]
    [InlineData("Foo\u00A0Bar", true)]
    [InlineData("Foo\u2003Bar", true)]
    [InlineData("Foo\tBar", false)]
    [InlineData("Foo\nBar", false)]
    [InlineData("Foo\rBar", false)]
    [InlineData("Foo\u2028Bar", false)]
    [InlineData("Foo\u2029Bar", false)]
    [InlineData("Foo\u200BBar", false)]
    [InlineData("Foo", true)]
    [InlineData("course:42", true)]
    [InlineData("course:value", true)]
    [InlineData(":course", true)]
    [InlineData("course:", false)]
    [InlineData("course::", false)]
    [InlineData("course: ", false)]
    [InlineData("course :", false)]
    [InlineData(":", false)]
    [InlineData(" : ", false)]
    public void IsValidTagName_ValidatesCharactersWhitespaceAndTrailingSeparator(string? name, bool expected)
    {
        Assert.Equal(expected, TagNameValidation.IsValidTagName(name));
    }

    [Theory]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("   ", "")]
    [InlineData(" Foo ", "Foo")]
    [InlineData("course:", "course")]
    [InlineData("course::", "course")]
    [InlineData("course: ", "course")]
    [InlineData(" course : ", "course")]
    [InlineData("course:42", "course:42")]
    [InlineData("course:value:", "course:value")]
    [InlineData(":", "")]
    [InlineData(" : ", "")]
    [InlineData("Known\u200BEvent", "KnownEvent")]
    [InlineData("Known\tEvent", "KnownEvent")]
    [InlineData("Known\u00A0Event", "Known\u00A0Event")]
    public void SanitizeTagName_RemovesForbiddenCharactersTrailingSeparatorAndWhitespace(string? name, string expected)
    {
        Assert.Equal(expected, TagNameValidation.SanitizeTagName(name));
    }
}
