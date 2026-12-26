using System.Collections.Immutable;
using System.Globalization;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Filin.Generators.Tests;

public sealed class EventTypeDeclarationAnalyzerTests
{
    [Fact]
    public async Task InvalidEventTypeNames_ReportDiagnostics()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("")]
            public sealed class EmptyEvent;

            [EventType("   ")]
            public sealed class WhitespaceOnlyEvent;

            [EventType(" Leading")]
            public sealed class LeadingWhitespaceEvent;

            [EventType("Trailing ")]
            public sealed class TrailingWhitespaceEvent;

            [EventType("Internal Name")]
            public sealed class InternalWhitespaceEvent;

            [EventType("Internal\tName", 1)]
            public sealed class InternalTabEvent;

            [EventType("Invalid\u200BName")]
            public sealed class FormatCharacterEvent;

            [EventType("Invalid\u2028Name")]
            public sealed class LineSeparatorEvent;

            [EventType("Versioned@1")]
            public sealed class VersionSuffixWithoutVersionEvent;

            [EventType("Versioned@1", 0)]
            public sealed class VersionedWithZeroVersionEvent;

            [EventType("Versioned@1", version: 1)]
            public sealed class VersionedWithNamedVersionEvent;

            [EventType("At@Allowed")]
            public sealed class AtCharacterEvent;

            [EventType("Valid")]
            public sealed class ValidEvent;
            """;

        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(8, diagnostics.Length);
        Assert.All(diagnostics, static diagnostic =>
            Assert.Equal(DiagnosticDescriptors.InvalidEventTypeNameId, diagnostic.Id));
    }

    [Fact]
    public async Task ConstantAndNullEventTypeNames_AreValidated()
    {
        const string source = """
            using Filin;

            namespace Sample;

            public static class Names
            {
                public const string Invalid = "Bad\tName";
            }

            [EventType(Names.Invalid)]
            public sealed class ConstantEvent;

            [EventType(null)]
            public sealed class NullEvent;
            """;

        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(2, diagnostics.Length);
        Assert.All(diagnostics, static diagnostic =>
            Assert.Equal(DiagnosticDescriptors.InvalidEventTypeNameId, diagnostic.Id));
    }

    [Fact]
    public async Task NamedArgumentsAndValidVersionedNames_AreValidated()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType(eventType: "Bad\tName", version: 1)]
            public sealed class InvalidNamedEvent;

            [EventType(eventType: "Valid Named", version: 2)]
            public sealed class ValidNamedEvent;

            [EventType("ValidPositional", 3)]
            public sealed class ValidPositionalEvent;
            """;

        var diagnostic = Assert.Single(await AnalyzeAsync(source));

        Assert.Equal(DiagnosticDescriptors.InvalidEventTypeNameId, diagnostic.Id);
    }

    [Fact]
    public async Task ForeignEventTypeAttributeWithSameName_IsIgnored()
    {
        const string source = """
            using System;

            namespace Other
            {
                [AttributeUsage(AttributeTargets.Class)]
                public sealed class EventTypeAttribute(string eventType, uint version) : Attribute;
            }

            namespace Sample
            {
                [Other.EventType("Bad\tName", 1)]
                public sealed class NotAnEvent;
            }
            """;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Theory]
    [InlineData("ru", "Некорректное имя типа события", "Имя типа события 'Bad@1' некорректно. Имя должно быть непустым, не начинаться и не заканчиваться пробельным символом, содержать хотя бы один непробельный символ и не содержать управляющие или невидимые форматирующие символы и разделители строк и абзацев; видимые пробелы допустимы только внутри имени; в [EventType] имя, оканчивающееся на '@<цифры>', требует аргумента версии.", "Filin использует имена типов событий как канонические идентификаторы в [EventType] и [QueryEventTypes]. Имена могут содержать видимые пробельные символы Unicode категории Zs и '@' только внутри имени: они должны содержать хотя бы один непробельный символ, не начинаться и не заканчиваться пробельным символом и не могут содержать управляющие символы, форматирующие символы Unicode и разделители строк и абзацев. В [EventType] имя, оканчивающееся на '@' с последующими цифрами, неоднозначно с формой Name@Version, поэтому версию нужно указывать аргументом атрибута.")]
    [InlineData("en", "Invalid event type name", "Event type name 'Bad@1' is invalid. Names must be non-empty, must not start or end with whitespace, contain a non-whitespace character, and must not contain control or invisible formatting characters or line/paragraph separators; printable spaces are allowed only inside a name; in [EventType], a name ending with '@<digits>' requires a version argument.", "Filin uses event type names as canonical identifiers in [EventType] and [QueryEventTypes]. Names may contain printable Unicode space separators (category Zs) and '@' only inside the name: they must contain at least one non-whitespace character, must not start or end with whitespace, and cannot contain control characters, Unicode formatting characters, or line and paragraph separators. In [EventType], a name ending with '@' followed by digits is ambiguous with the Name@Version form and requires the version to be supplied as the attribute argument.")]
    [InlineData("de", "Invalid event type name", "Event type name 'Bad@1' is invalid. Names must be non-empty, must not start or end with whitespace, contain a non-whitespace character, and must not contain control or invisible formatting characters or line/paragraph separators; printable spaces are allowed only inside a name; in [EventType], a name ending with '@<digits>' requires a version argument.", "Filin uses event type names as canonical identifiers in [EventType] and [QueryEventTypes]. Names may contain printable Unicode space separators (category Zs) and '@' only inside the name: they must contain at least one non-whitespace character, must not start or end with whitespace, and cannot contain control characters, Unicode formatting characters, or line and paragraph separators. In [EventType], a name ending with '@' followed by digits is ambiguous with the Name@Version form and requires the version to be supplied as the attribute argument.")]
    public async Task Diagnostic_IsLocalizedWithEnglishFallback(
        string cultureName,
        string expectedTitle,
        string expectedMessage,
        string expectedDescription)
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("Bad@1")]
            public sealed class InvalidEvent;
            """;

        var culture = CultureInfo.GetCultureInfo(cultureName);
        var descriptor = DiagnosticDescriptors.InvalidEventTypeName;
        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(expectedTitle, descriptor.Title.ToString(culture));
        Assert.Equal(expectedMessage, diagnostics.Single().GetMessage(culture));
        Assert.Equal(expectedDescription, descriptor.Description.ToString(culture));
    }

    [Fact]
    public void DiagnosticDescriptor_HasMetadataAndHelpLink()
    {
        var descriptor = DiagnosticDescriptors.InvalidEventTypeName;
        var invariantCulture = CultureInfo.InvariantCulture;

        Assert.Equal(DiagnosticDescriptors.InvalidEventTypeNameId, descriptor.Id);
        Assert.Equal("Naming", descriptor.Category);
        Assert.Equal(DiagnosticSeverity.Warning, descriptor.DefaultSeverity);
        Assert.Equal("https://github.com/ppetukhov/filin/blob/main/docs/en/analyzer-rules.md#filin302", descriptor.HelpLinkUri);
        Assert.EndsWith(".", descriptor.MessageFormat.ToString(invariantCulture), StringComparison.Ordinal);
        Assert.DoesNotContain("{", descriptor.Title.ToString(invariantCulture), StringComparison.Ordinal);
    }

    static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(string source)
    {
        var compilation = GeneratorHarness.CreateCompilation(source);

        Assert.Empty(compilation.GetDiagnostics(TestContext.Current.CancellationToken).Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));

        var diagnostics = await compilation
            .WithAnalyzers([new EventTypeDeclarationAnalyzer()])
            .GetAnalyzerDiagnosticsAsync(TestContext.Current.CancellationToken);

        return
        [
            .. diagnostics
                .Where(static diagnostic => diagnostic.Id == DiagnosticDescriptors.InvalidEventTypeNameId)
                .OrderBy(static diagnostic => diagnostic.Location.SourceSpan.Start)
        ];
    }
}
