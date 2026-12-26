namespace Filin.Generators.Tests;

public sealed class EventTypeNameValidationTests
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
    [InlineData("Foo@1", true)]
    [InlineData("Known@abc", true)]
    public void IsValidName_ValidatesCharactersAndWhitespace(string? name, bool expected)
    {
        Assert.Equal(expected, EventTypeNameValidation.IsValidName(name));
    }

    [Theory]
    [InlineData("Foo", false, true)]
    [InlineData("Foo", true, true)]
    [InlineData("Foo@1", false, false)]
    [InlineData("Foo@1", true, true)]
    [InlineData("Foo@0", false, false)]
    [InlineData("Foo@0", true, true)]
    [InlineData("Foo@01", false, false)]
    [InlineData("Foo@1@2", false, false)]
    [InlineData("Foo@1@2", true, true)]
    [InlineData("Foo@", false, true)]
    [InlineData("Foo@abc", false, true)]
    [InlineData("Foo@1abc", false, true)]
    [InlineData("Foo@1 ", false, false)]
    [InlineData("Foo@1 ", true, false)]
    [InlineData(" Foo@1", false, false)]
    [InlineData("@1", false, false)]
    [InlineData("   ", false, false)]
    public void IsValidEventTypeName_RejectsVersionSuffixWithoutVersionArgument(
        string? name,
        bool versionSpecified,
        bool expected)
    {
        Assert.Equal(expected, EventTypeNameValidation.IsValidEventTypeName(name, versionSpecified));
    }

    [Theory]
    [InlineData("Known@1", "Known", "1", 1, true)]
    [InlineData("Course Created@2", "Course Created", "2", 2, true)]
    [InlineData("Known@0", "Known", "0", 0, true)]
    [InlineData("Known@01", "Known", "01", 1, true)]
    [InlineData("Known@1@2", "Known@1", "2", 2, true)]
    [InlineData("Known@4294967295", "Known", "4294967295", uint.MaxValue, true)]
    [InlineData("Known@4294967296", "", "", 0, false)]
    [InlineData("Known@abc", "", "", 0, false)]
    [InlineData("Known@", "", "", 0, false)]
    [InlineData("Known@1 ", "", "", 0, false)]
    [InlineData("Known", "", "", 0, false)]
    [InlineData("@1", "", "1", 1, true)]
    public void TryParseVersionSuffix_ParsesTrailingVersion(
        string name,
        string expectedBaseName,
        string expectedVersionText,
        uint expectedVersion,
        bool expected)
    {
        var result = EventTypeNameValidation.TryParseVersionSuffix(
            name,
            out var baseName,
            out var versionText,
            out var version);

        Assert.Equal(expected, result);
        Assert.Equal(expectedBaseName, baseName);
        Assert.Equal(expectedVersionText, versionText);
        Assert.Equal(expectedVersion, version);
    }

    [Theory]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("   ", "")]
    [InlineData(" Foo ", "Foo")]
    [InlineData("Known Event", "Known Event")]
    [InlineData("Known Event ", "Known Event")]
    [InlineData(" Known@1 ", "Known@1")]
    [InlineData(" Known\u200B ", "Known")]
    [InlineData("Known@1", "Known@1")]
    [InlineData("Known\tEvent", "KnownEvent")]
    [InlineData("Known\nEvent", "KnownEvent")]
    [InlineData("Known\u2028Event", "KnownEvent")]
    [InlineData("Known\u200BEvent", "KnownEvent")]
    [InlineData("Known\u00A0Event", "Known\u00A0Event")]
    public void SanitizeEventTypeName_RemovesForbiddenCharactersAndTrimsWhitespace(string? name, string expected)
    {
        Assert.Equal(expected, EventTypeNameValidation.SanitizeEventTypeName(name));
    }
}
