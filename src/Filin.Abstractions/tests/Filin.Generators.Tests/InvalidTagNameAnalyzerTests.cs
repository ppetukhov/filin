using System.Collections.Immutable;
using System.Globalization;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Filin.Generators.Tests;

public sealed class InvalidTagNameAnalyzerTests
{
    [Fact]
    public async Task InvalidTagNames_ReportDiagnosticsInAllAttributes()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [EventTag("")]
            public sealed class EmptyEventTag;

            [EventTag("   ")]
            public sealed class WhitespaceEventTag;

            [EventTag(" Leading")]
            public sealed class LeadingWhitespaceEventTag;

            [EventTag("Trailing ")]
            public sealed class TrailingWhitespaceEventTag;

            [EventTag("Internal\tName")]
            public sealed class ControlCharacterEventTag;

            [EventTag("Invalid\u200BName")]
            public sealed class FormatCharacterEventTag;

            [EventTag("Invalid\u2028Name")]
            public sealed class LineSeparatorEventTag;

            [EventTag("course:")]
            public sealed class TrailingSeparatorEventTag;

            [EventTag("course")]
            public sealed class ValidEventTag;

            public sealed record Course([EventTag("course:")] Guid Id);

            [QueryTags("course:")]
            public sealed class QueryTagsTrailingSeparator;

            [QueryTagParameters("course:")]
            public sealed class QueryTagParametersTrailingSeparator;

            [QueryTagParameters("course", From = "new-course:")]
            public sealed class FromTrailingSeparator;

            [QueryTags("course:42", "Two Words")]
            [QueryTagParameters("course", From = "new-course")]
            public sealed class ValidQueryTags;
            """;

        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(12, diagnostics.Length);
        Assert.All(diagnostics, static diagnostic =>
            Assert.Equal(DiagnosticDescriptors.InvalidTagNameId, diagnostic.Id));
    }

    [Fact]
    public async Task ConstantAndNullTagNames_AreValidated()
    {
        const string source = """
            using Filin;

            namespace Sample;

            public static class Tags
            {
                public const string Invalid = "Bad\tName";
            }

            [EventTag(Tags.Invalid)]
            public sealed class ConstantEventTag;

            [EventTag(null)]
            public sealed class NullEventTag;

            [QueryTagParameters(From = null)]
            public sealed class NullFrom;
            """;

        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(3, diagnostics.Length);
        Assert.All(diagnostics, static diagnostic =>
            Assert.Equal(DiagnosticDescriptors.InvalidTagNameId, diagnostic.Id));
    }

    [Fact]
    public async Task NamedArgumentsAndValidTags_AreValidated()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventTag(tag: "Bad\tName")]
            public sealed class InvalidNamedEventTag;

            [EventTag(tag: "Valid Named")]
            public sealed class ValidNamedEventTag;

            [QueryTags(queryId: 1, eventTags: "course:42")]
            public sealed class ValidQueryTags;

            [QueryTagParameters(queryId: 1, tagParameters: "course", From = "new-course:")]
            public sealed class InvalidNamedFrom;
            """;

        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(2, diagnostics.Length);
        Assert.All(diagnostics, static diagnostic =>
            Assert.Equal(DiagnosticDescriptors.InvalidTagNameId, diagnostic.Id));
    }

    [Fact]
    public async Task ForeignTagAttributeWithSameName_IsIgnored()
    {
        const string source = """
            using System;

            namespace Other
            {
                [AttributeUsage(AttributeTargets.Class)]
                public sealed class EventTagAttribute(string tag) : Attribute;
            }

            namespace Sample
            {
                [Other.EventTag("course:")]
                public sealed class NotAnEventTag;
            }
            """;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Theory]
    [InlineData("ru", "Некорректное имя тега", "Имя тега 'course:' некорректно. Тег должен быть непустым, не начинаться и не заканчиваться пробельным символом, содержать хотя бы один непробельный символ и не заканчиваться на ':'; он не должен содержать управляющие или невидимые форматирующие символы и разделители строк и абзацев, а видимые пробелы допустимы только внутри тега.", "Filin использует значения [EventTag], [QueryTags] и [QueryTagParameters] как имена и префиксы тегов. Теги могут содержать видимые пробельные символы Unicode категории Zs только внутри значения, должны содержать хотя бы один непробельный символ, не начинаться и не заканчиваться пробельным символом и не могут содержать управляющие символы, форматирующие символы Unicode и разделители строк и абзацев. Тег не должен заканчиваться на ':', потому что Filin сам добавляет ':' как разделитель между префиксом тега и его значением; завершающее ':' создаёт пустой суффикс или двойной разделитель.")]
    [InlineData("en", "Invalid tag name", "Tag name 'course:' is invalid. Tags must be non-empty, must not start or end with whitespace, must contain a non-whitespace character, must not end with ':'; they must not contain control or invisible formatting characters or line/paragraph separators, and printable spaces are allowed only inside a tag.", "Filin uses [EventTag], [QueryTags], and [QueryTagParameters] values as tag names and tag prefixes. Tags may contain printable Unicode space separators (category Zs) only inside the value, must contain at least one non-whitespace character, must not start or end with whitespace, and cannot contain control characters, Unicode formatting characters, or line and paragraph separators. A tag must not end with ':' because Filin adds ':' itself as the separator between a tag prefix and its value; a trailing ':' produces an empty suffix or a double separator.")]
    [InlineData("de", "Invalid tag name", "Tag name 'course:' is invalid. Tags must be non-empty, must not start or end with whitespace, must contain a non-whitespace character, must not end with ':'; they must not contain control or invisible formatting characters or line/paragraph separators, and printable spaces are allowed only inside a tag.", "Filin uses [EventTag], [QueryTags], and [QueryTagParameters] values as tag names and tag prefixes. Tags may contain printable Unicode space separators (category Zs) only inside the value, must contain at least one non-whitespace character, must not start or end with whitespace, and cannot contain control characters, Unicode formatting characters, or line and paragraph separators. A tag must not end with ':' because Filin adds ':' itself as the separator between a tag prefix and its value; a trailing ':' produces an empty suffix or a double separator.")]
    public async Task Diagnostic_IsLocalizedWithEnglishFallback(
        string cultureName,
        string expectedTitle,
        string expectedMessage,
        string expectedDescription)
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventTag("course:")]
            public sealed class InvalidTag;
            """;

        var culture = CultureInfo.GetCultureInfo(cultureName);
        var descriptor = DiagnosticDescriptors.InvalidTagName;
        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(expectedTitle, descriptor.Title.ToString(culture));
        Assert.Equal(expectedMessage, diagnostics.Single().GetMessage(culture));
        Assert.Equal(expectedDescription, descriptor.Description.ToString(culture));
    }

    [Fact]
    public void DiagnosticDescriptor_HasMetadataAndHelpLink()
    {
        var descriptor = DiagnosticDescriptors.InvalidTagName;
        var invariantCulture = CultureInfo.InvariantCulture;

        Assert.Equal(DiagnosticDescriptors.InvalidTagNameId, descriptor.Id);
        Assert.Equal("Naming", descriptor.Category);
        Assert.Equal(DiagnosticSeverity.Warning, descriptor.DefaultSeverity);
        Assert.Equal("https://github.com/ppetukhov/filin/blob/main/docs/en/analyzer-rules.md#filin502", descriptor.HelpLinkUri);
        Assert.EndsWith(".", descriptor.MessageFormat.ToString(invariantCulture), StringComparison.Ordinal);
        Assert.DoesNotContain("{", descriptor.Title.ToString(invariantCulture), StringComparison.Ordinal);
    }

    static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(string source)
    {
        var compilation = GeneratorHarness.CreateCompilation(source);

        Assert.Empty(compilation.GetDiagnostics(TestContext.Current.CancellationToken).Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));

        var diagnostics = await compilation
            .WithAnalyzers([new InvalidTagNameAnalyzer()])
            .GetAnalyzerDiagnosticsAsync(TestContext.Current.CancellationToken);

        return
        [
            .. diagnostics
                .Where(static diagnostic => diagnostic.Id == DiagnosticDescriptors.InvalidTagNameId)
                .OrderBy(static diagnostic => diagnostic.Location.SourceSpan.Start)
        ];
    }
}
