using System.Collections.Immutable;
using System.Globalization;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Filin.Generators.Tests;

public sealed class QueryEventTypesAnalyzerTests
{
    const string Events = """
        [EventType("CourseCreated")]
        public sealed class CourseCreated;

        [EventType("CourseRenamed", 1)]
        public sealed class CourseRenamedV1;

        [EventType("CourseScheduled", 2026_02)]
        public sealed class CourseScheduledV202602;
        """;

    [Fact]
    public async Task DeclaredEventTypesAndVersions_ReportNoDiagnostics()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("CourseCreated", "CourseRenamed@1", "CourseScheduled@202602")]
            [QueryEventTypes(1, "CourseCreated")]
            public sealed class Projector;

            """ + Events;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task MissingNamesAndVersions_ReportOneDiagnosticPerValue()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("CourseCreated", "Missing", "CourseRenamed", "CourseRenamed@1", "CourseRenamed@0", "CourseRenamed@2")]
            public sealed class Projector;

            """ + Events;

        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(
            ["Missing", "CourseRenamed", "CourseRenamed@0", "CourseRenamed@2"],
            diagnostics.Select(static diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture).Split('\'')[1]).ToArray());
        Assert.All(diagnostics, static diagnostic =>
        {
            Assert.Equal(DiagnosticDescriptors.UnknownQueryEventTypeId, diagnostic.Id);
            Assert.Equal(DiagnosticSeverity.Warning, diagnostic.Severity);
        });
    }

    [Fact]
    public async Task ExplicitZeroVersion_MatchesVersionlessEvent()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("CourseCreated", 0)]
            public sealed class CourseCreated;

            [QueryEventTypes("CourseCreated")]
            public sealed class Projector;
            """;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task DiagnosticLocation_PointsToEachStringExpression()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("Known", "Missing")]
            public sealed class Projector;

            [EventType("Known")]
            public sealed class Known;
            """;

        var diagnostic = Assert.Single(await AnalyzeAsync(source));
        var span = diagnostic.Location.SourceSpan;

        Assert.Equal("\"Missing\"", source.Substring(span.Start, span.Length));
    }

    [Fact]
    public async Task ConstantsAndNameOf_AreResolved()
    {
        const string source = """
            using Filin;

            namespace Sample;

            public static class Names
            {
                public const string EventName = "Known";
                public const string MissingName = "Absent";
            }

            [QueryEventTypes(Names.EventName, nameof(Known), Names.MissingName)]
            public sealed class Projector;

            [EventType("Known")]
            public sealed class Known;
            """;

        var diagnostic = Assert.Single(await AnalyzeAsync(source));
        var span = diagnostic.Location.SourceSpan;

        Assert.Contains("Absent", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.Equal("Names.MissingName", source.Substring(span.Start, span.Length));
    }

    [Fact]
    public async Task EmptyAndWhitespaceOnlyValues_ReportInvalidNameDiagnostics()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("   ", "")]
            public sealed class Projector;
            """;

        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(2, diagnostics.Length);
        Assert.All(diagnostics, static diagnostic =>
            Assert.Equal(DiagnosticDescriptors.InvalidEventTypeNameId, diagnostic.Id));
    }

    [Fact]
    public async Task InternalWhitespaceAndAtInQueryEventValues_AreMatchedExactly()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("Known Event", "Known@abc", "Known@1")]
            public sealed class Projector;

            [EventType("Known Event")]
            public sealed class InternalSpaceEvent;

            [EventType("Known@abc")]
            public sealed class AtEvent;

            [EventType("Known", 1)]
            public sealed class KnownV1;
            """;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task LeadingTrailingWhitespaceInQueryEventValues_ReportsInvalidNameDiagnostics()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(" Known", "Known ", " Known Event ")]
            public sealed class Projector;

            [EventType("Known")]
            public sealed class Known;
            """;

        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(3, diagnostics.Length);
        Assert.All(diagnostics, static diagnostic =>
            Assert.Equal(DiagnosticDescriptors.InvalidEventTypeNameId, diagnostic.Id));
    }

    [Fact]
    public async Task WhitespaceInsideArrayValues_AreValidatedPerElement()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(1, new string[] { "Known", "Known Event" })]
            [QueryEventTypes(2, new[] { "Known@Value" })]
            public sealed class Projector;

            [EventType("Known")]
            public sealed class Known;

            [EventType("Known Event")]
            public sealed class KnownEvent;

            [EventType("Known@Value")]
            public sealed class AtValueEvent;
            """;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task ForbiddenCharactersInsideArrayValues_ReportInvalidNameDiagnostics()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(1, new string[] { "Known\u200B" })]
            [QueryEventTypes(2, new[] { "Known\tEvent" })]
            public sealed class Projector;

            [EventType("Known")]
            public sealed class Known;
            """;

        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(2, diagnostics.Length);
        Assert.All(diagnostics, static diagnostic =>
            Assert.Equal(DiagnosticDescriptors.InvalidEventTypeNameId, diagnostic.Id));
    }

    [Fact]
    public async Task NullQueryEventValue_ReportsInvalidNameDiagnostic()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(new string[] { null })]
            public sealed class Projector;
            """;

        var diagnostic = Assert.Single(await AnalyzeAsync(source));

        Assert.Equal(DiagnosticDescriptors.InvalidEventTypeNameId, diagnostic.Id);
    }

    [Fact]
    public async Task ExplicitArrayArgument_IsCheckedPerElement()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(1, new[] { "Known", "Missing" })]
            public sealed class Projector;

            [EventType("Known")]
            public sealed class Known;
            """;

        var diagnostic = Assert.Single(await AnalyzeAsync(source));

        Assert.Contains("Missing", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExplicitArrayCreationArgument_IsCheckedPerElement()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(1, new string[] { "Known", "Missing" })]
            public sealed class Projector;

            [EventType("Known")]
            public sealed class Known;
            """;

        var diagnostic = Assert.Single(await AnalyzeAsync(source));

        Assert.Contains("Missing", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task NamedArguments_AreResolved()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(queryId: 1, eventTypes: new[] { "Known", "Missing" })]
            public sealed class Projector;

            [EventType("Known")]
            public sealed class Known;
            """;

        var diagnostic = Assert.Single(await AnalyzeAsync(source));

        Assert.Contains("Missing", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task NestedEventTypes_AreRecognized()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("NestedEvent@1")]
            public sealed class Projector;

            public static class Events
            {
                [EventType("NestedEvent", 1)]
                public sealed class NestedEvent;
            }
            """;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task EventTypesFromReferencedAssembly_AreRecognized()
    {
        const string referencedSource = """
            using Filin;

            namespace Contracts;

            [EventType("ExternalEvent", 3)]
            public sealed class ExternalEvent;
            """;
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("ExternalEvent@3", "ExternalEvent")]
            public sealed class Projector;
            """;
        var reference = CreateReference(referencedSource, "Contracts");

        var diagnostic = Assert.Single(await AnalyzeAsync(source, [reference]));

        Assert.Contains("'ExternalEvent'", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ForeignAttributeWithSameName_IsIgnored()
    {
        const string source = """
            using System;

            namespace Other
            {
                [AttributeUsage(AttributeTargets.Class)]
                public sealed class QueryEventTypesAttribute(params string[] eventTypes) : Attribute;
            }

            namespace Sample
            {
                [Other.QueryEventTypes("Missing")]
                public sealed class Projector;
            }
            """;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Theory]
    [InlineData("ru", "Неизвестный тип события в [QueryEventTypes]", "Тип события 'Missing' не объявлен атрибутом [EventType]. Объявленные варианты: —. Укажите объявленное имя типа события или удалите значение из [QueryEventTypes].", "Filin сопоставляет значения [QueryEventTypes] с каноническими именами типов событий. Событие версии 0 использует имя без суффикса, а ненулевая версия — форму 'Name@Version'; необъявленное имя или версия создают запрос, который не сможет сопоставить событие.")]
    [InlineData("en", "Unknown event type in [QueryEventTypes]", "Event type 'Missing' is not declared by [EventType]. Declared alternatives: —. Use a declared event type name or remove the value from [QueryEventTypes].", "Filin matches [QueryEventTypes] entries against canonical event type names. A version 0 event uses its name without a suffix, while a non-zero version uses the 'Name@Version' form; an undeclared name or version produces a query that cannot match the event.")]
    [InlineData("de", "Unknown event type in [QueryEventTypes]", "Event type 'Missing' is not declared by [EventType]. Declared alternatives: —. Use a declared event type name or remove the value from [QueryEventTypes].", "Filin matches [QueryEventTypes] entries against canonical event type names. A version 0 event uses its name without a suffix, while a non-zero version uses the 'Name@Version' form; an undeclared name or version produces a query that cannot match the event.")]
    public async Task Diagnostic_IsLocalizedWithEnglishFallback(
        string cultureName,
        string expectedTitle,
        string expectedMessage,
        string expectedDescription)
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("Missing")]
            public sealed class Projector;
            """;

        var culture = CultureInfo.GetCultureInfo(cultureName);
        var descriptor = DiagnosticDescriptors.UnknownQueryEventType;
        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(expectedTitle, descriptor.Title.ToString(culture));
        Assert.Equal(expectedMessage, diagnostics.Single().GetMessage(culture));
        Assert.Equal(expectedDescription, descriptor.Description.ToString(culture));
    }

    [Fact]
    public void DiagnosticDescriptor_HasMetadataAndHelpLink()
    {
        var descriptor = DiagnosticDescriptors.UnknownQueryEventType;
        var invariantCulture = CultureInfo.InvariantCulture;

        Assert.Equal(DiagnosticDescriptors.UnknownQueryEventTypeId, descriptor.Id);
        Assert.Equal("Design", descriptor.Category);
        Assert.Equal(DiagnosticSeverity.Warning, descriptor.DefaultSeverity);
        Assert.Equal("https://github.com/ppetukhov/filin/blob/main/docs/en/analyzer-rules.md#filin301", descriptor.HelpLinkUri);
        Assert.EndsWith(".", descriptor.MessageFormat.ToString(invariantCulture), StringComparison.Ordinal);
        Assert.DoesNotContain("{", descriptor.Title.ToString(invariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task UnknownEventType_SuggestsDeclaredAlternativeWithRelatedLocation()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("CourseRenamed", 1)]
            public sealed class CourseRenamedV1;

            [QueryEventTypes("CourseRenamed")]
            public sealed class Projector;
            """;

        var diagnostic = Assert.Single(await AnalyzeAsync(source));

        Assert.Contains("'CourseRenamed@1'", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        var related = Assert.Single(diagnostic.AdditionalLocations);
        Assert.Contains("CourseRenamedV1", source.Substring(related.SourceSpan.Start, related.SourceSpan.Length), StringComparison.Ordinal);
    }

    static PortableExecutableReference CreateReference(string source, string assemblyName)
    {
        var compilation = CSharpCompilation.Create(
            assemblyName,
            [CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Preview))],
            GeneratorHarness.MetadataReferences,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var stream = new MemoryStream();
        var result = compilation.Emit(stream);

        Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics));

        return MetadataReference.CreateFromImage(stream.ToArray());
    }

    static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(string source, IEnumerable<MetadataReference>? references = null)
    {
        var compilation = GeneratorHarness.CreateCompilation(source);

        if (references is not null)
        {
            compilation = compilation.AddReferences(references);
        }

        Assert.Empty(compilation.GetDiagnostics().Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));

        var diagnostics = await compilation
            .WithAnalyzers([new QueryEventTypesAnalyzer()])
            .GetAnalyzerDiagnosticsAsync();

        return
        [
            .. diagnostics
                .Where(static diagnostic =>
                    diagnostic.Id is DiagnosticDescriptors.UnknownQueryEventTypeId or DiagnosticDescriptors.InvalidEventTypeNameId)
                .OrderBy(static diagnostic => diagnostic.Location.SourceSpan.Start)
        ];
    }
}
