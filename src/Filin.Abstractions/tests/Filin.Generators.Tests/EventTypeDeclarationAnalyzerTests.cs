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

            [EventType("Valid")]
            public sealed class ValidEvent;
            """;

        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(6, diagnostics.Length);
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
                public const string Invalid = "Bad Name";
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

            [EventType(eventType: "Bad Name", version: 1)]
            public sealed class InvalidNamedEvent;

            [EventType(eventType: "ValidNamed", version: 2)]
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
                [Other.EventType("Bad Name", 1)]
                public sealed class NotAnEvent;
            }
            """;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Theory]
    [InlineData("ru", "Некорректное имя типа события", "Имя типа события 'Bad Name' некорректно. Имя типа события должно быть непустым и не должно содержать пробельные символы; используйте имя без пробельных символов.", "Filin использует имена типов событий как канонические идентификаторы в [EventType] и [QueryEventTypes]. Имя типа события не может быть пустым или содержать пробельные символы, включая пробелы в начале, конце и внутри имени.")]
    [InlineData("en", "Invalid event type name", "Event type name 'Bad Name' is invalid. Event type names must be non-empty and must not contain whitespace characters; use a name without whitespace.", "Filin uses event type names as canonical identifiers in [EventType] and [QueryEventTypes]. An event type name cannot be empty or contain any whitespace character, including leading, trailing, or internal whitespace.")]
    [InlineData("de", "Invalid event type name", "Event type name 'Bad Name' is invalid. Event type names must be non-empty and must not contain whitespace characters; use a name without whitespace.", "Filin uses event type names as canonical identifiers in [EventType] and [QueryEventTypes]. An event type name cannot be empty or contain any whitespace character, including leading, trailing, or internal whitespace.")]
    public async Task Diagnostic_IsLocalizedWithEnglishFallback(
        string cultureName,
        string expectedTitle,
        string expectedMessage,
        string expectedDescription)
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("Bad Name")]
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
        Assert.Equal("Usage", descriptor.Category);
        Assert.Equal(DiagnosticSeverity.Warning, descriptor.DefaultSeverity);
        Assert.Equal("https://github.com/ppetukhov/filin/blob/main/docs/en/analyzer-rules.md#filin007", descriptor.HelpLinkUri);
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
