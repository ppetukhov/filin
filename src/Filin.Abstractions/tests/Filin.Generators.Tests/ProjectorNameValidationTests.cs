namespace Filin.Generators.Tests;

public sealed class ProjectorNameValidationTests
{
    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData(" Foo", false)]
    [InlineData("Foo ", false)]
    [InlineData("Foo\tBar", false)]
    [InlineData("Foo\u2028Bar", false)]
    [InlineData("Foo\u200BBar", false)]
    [InlineData("Foo Bar", true)]
    [InlineData("Foo\u00A0Bar", true)]
    [InlineData("Foo@Bar", true)]
    public void IsValidProjectorName_ValidatesCharactersAndWhitespace(string? name, bool expected)
    {
        Assert.Equal(expected, ProjectorNameValidation.IsValidProjectorName(name, versionSpecified: true));
    }

    [Theory]
    [InlineData("Foo@1", false, false)]
    [InlineData("Foo@1", true, true)]
    [InlineData("Foo@1@2", false, false)]
    [InlineData("Foo@1@2", true, true)]
    [InlineData("@1", false, false)]
    [InlineData("Foo@", false, true)]
    [InlineData("Foo@Bar", false, true)]
    [InlineData("Foo", false, true)]
    public void IsValidProjectorName_ValidatesVersionSuffixOnlyWhenVersionIsOmitted(string? name, bool versionSpecified, bool expected)
    {
        Assert.Equal(expected, ProjectorNameValidation.IsValidProjectorName(name, versionSpecified));
    }

    [Theory]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("   ", "")]
    [InlineData(" Foo ", "Foo")]
    [InlineData("Foo Bar", "Foo Bar")]
    [InlineData("Known\u200B", "Known")]
    [InlineData("Known\tName", "KnownName")]
    [InlineData("Known\u00A0Name", "Known\u00A0Name")]
    public void SanitizeProjectorName_RemovesForbiddenCharactersAndWhitespace(string? name, string expected)
    {
        Assert.Equal(expected, ProjectorNameValidation.SanitizeProjectorName(name));
    }
}
