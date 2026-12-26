using System.Collections.Immutable;
using System.Globalization;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Filin.Generators.Tests;

public sealed class UnusedEventTypeAnalyzerTests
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
    public async Task UsedEventTypes_ReportNoDiagnostics()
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
    public async Task UnusedEventTypes_ReportCanonicalNames()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("CourseCreated")]
            public sealed class Projector;

            """ + Events;

        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(
            ["CourseRenamed@1", "CourseScheduled@202602"],
            diagnostics.Select(static diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture).Split('\'')[1]).ToArray());
        Assert.All(diagnostics, static diagnostic =>
        {
            Assert.Equal(DiagnosticDescriptors.UnusedEventTypeId, diagnostic.Id);
            Assert.Equal(DiagnosticSeverity.Warning, diagnostic.Severity);
        });
    }

    [Fact]
    public async Task VersionIsMatchedByExactCanonicalName()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("CourseRenamed", "CourseCreated@0")]
            public sealed class Projector;

            [EventType("CourseRenamed", 1)]
            public sealed class CourseRenamedV1;

            [EventType("CourseCreated")]
            public sealed class CourseCreated;
            """;

        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(
            ["CourseRenamed@1", "CourseCreated"],
            diagnostics.Select(static diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture).Split('\'')[1]).ToArray());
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
    public async Task ConstantsAndNameOf_AreResolved()
    {
        const string source = """
            using Filin;

            namespace Sample;

            public static class Names
            {
                public const string Created = "CourseCreated";
                public const string Renamed = "CourseRenamed";
                public const string RenamedV1 = "CourseRenamed@1";
            }

            [EventType(Names.Created)]
            public sealed class CourseCreated;

            [EventType(Names.Renamed, 1)]
            public sealed class CourseRenamedV1;

            [EventType("CourseScheduled", 2026_02)]
            public sealed class CourseScheduled;

            [QueryEventTypes(Names.Created, nameof(CourseCreated), Names.RenamedV1, "CourseScheduled@202602")]
            public sealed class Projector;
            """;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task NamedArgumentsAndExplicitArrays_AreResolved()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType(eventType: "CourseRenamed", version: 2)]
            public sealed class CourseRenamedV2;

            [EventType(eventType: "CourseCreated", version: 0)]
            public sealed class CourseCreated;

            [QueryEventTypes(queryId: 1, eventTypes: new[] { "CourseRenamed@2", "CourseCreated" })]
            public sealed class Projector;
            """;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task DiagnosticLocation_PointsToEventTypeAttribute()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("Unused")]
            public sealed class Unused;
            """;

        var diagnostic = Assert.Single(await AnalyzeAsync(source));
        var span = diagnostic.Location.SourceSpan;

        Assert.Equal("EventType(\"Unused\")", source.Substring(span.Start, span.Length));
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
    public async Task QueryEventTypesFromReferencedAssembly_CountAsUsage()
    {
        const string referencedSource = """
            using Filin;

            namespace Contracts;

            [EventType("ExternalOnly", 3)]
            public sealed class ExternalOnly;

            [QueryEventTypes("SharedEvent@2")]
            public sealed class Projector;
            """;
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("SharedEvent", 2)]
            public sealed class SharedEvent;

            [EventType("UnusedEvent")]
            public sealed class UnusedEvent;
            """;
        var reference = CreateReference(referencedSource, "Contracts");

        var diagnostic = Assert.Single(await AnalyzeAsync(source, [reference]));

        Assert.Contains("'UnusedEvent'", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task InvalidEventTypeNames_ReportNoUnusedDiagnostics()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("")]
            public sealed class EmptyEvent;

            [EventType("   ")]
            public sealed class WhitespaceEvent;

            [EventType("Bad\tName")]
            public sealed class InvalidNameEvent;

            [EventType("Versioned@1")]
            public sealed class InvalidVersionSuffixEvent;

            [EventType(null)]
            public sealed class NullNameEvent;
            """;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task ForeignAttributesWithSameName_AreIgnored()
    {
        const string source = """
            using System;

            using Filin;

            namespace Other
            {
                [AttributeUsage(AttributeTargets.Class)]
                public sealed class QueryEventTypesAttribute(params string[] eventTypes) : Attribute;

                [AttributeUsage(AttributeTargets.Class)]
                public sealed class EventTypeAttribute(string eventType) : Attribute;
            }

            namespace Sample
            {
                [Other.QueryEventTypes("Unused")]
                public sealed class Projector;

                [Other.EventType("ForeignEvent")]
                public sealed class ForeignEvent;

                [EventType("Unused")]
                public sealed class UnusedEvent;
            }
            """;

        var diagnostic = Assert.Single(await AnalyzeAsync(source));

        Assert.Contains("'Unused'", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task DuplicateDeclarations_UseSameCanonicalName()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("SameEvent")]
            public sealed class FirstEvent;

            [EventType("SameEvent")]
            public sealed class SecondEvent;

            [QueryEventTypes("SameEvent")]
            public sealed class Projector;
            """;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Theory]
    [InlineData("ru", "Тип события не выбирается запросами", "Тип события 'Unused' не выбирается ни одним [QueryEventTypes] в текущей компиляции или её ссылках. Добавьте его в запрос или удалите атрибут [EventType].", "Filin сопоставляет значения [QueryEventTypes] с каноническими именами типов событий с учётом их версии. Тип события, на который не ссылается ни один запрос, никогда не будет выбран сгенерированными запросами; укажите его каноническое имя в [QueryEventTypes] или удалите атрибут [EventType].")]
    [InlineData("en", "Event type is never selected", "Event type 'Unused' is not selected by any [QueryEventTypes] in this compilation or its references. Add it to a query or remove the [EventType] attribute.", "Filin matches [QueryEventTypes] entries against canonical event type names, including their version. An event type that no query references is never selected by generated queries; reference its canonical name in [QueryEventTypes] or remove the [EventType] attribute.")]
    [InlineData("de", "Event type is never selected", "Event type 'Unused' is not selected by any [QueryEventTypes] in this compilation or its references. Add it to a query or remove the [EventType] attribute.", "Filin matches [QueryEventTypes] entries against canonical event type names, including their version. An event type that no query references is never selected by generated queries; reference its canonical name in [QueryEventTypes] or remove the [EventType] attribute.")]
    public async Task Diagnostic_IsLocalizedWithEnglishFallback(
        string cultureName,
        string expectedTitle,
        string expectedMessage,
        string expectedDescription)
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("Unused")]
            public sealed class Unused;
            """;

        var culture = CultureInfo.GetCultureInfo(cultureName);
        var descriptor = DiagnosticDescriptors.UnusedEventType;
        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(expectedTitle, descriptor.Title.ToString(culture));
        Assert.Equal(expectedMessage, diagnostics.Single().GetMessage(culture));
        Assert.Equal(expectedDescription, descriptor.Description.ToString(culture));
    }

    [Fact]
    public void DiagnosticDescriptor_HasMetadataAndHelpLink()
    {
        var descriptor = DiagnosticDescriptors.UnusedEventType;
        var invariantCulture = CultureInfo.InvariantCulture;

        Assert.Equal(DiagnosticDescriptors.UnusedEventTypeId, descriptor.Id);
        Assert.Equal("Design", descriptor.Category);
        Assert.Equal(DiagnosticSeverity.Warning, descriptor.DefaultSeverity);
        Assert.Equal("https://github.com/ppetukhov/filin/blob/main/docs/en/analyzer-rules.md#filin303", descriptor.HelpLinkUri);
        Assert.EndsWith(".", descriptor.MessageFormat.ToString(invariantCulture), StringComparison.Ordinal);
        Assert.DoesNotContain("{", descriptor.Title.ToString(invariantCulture), StringComparison.Ordinal);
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
            .WithAnalyzers([new UnusedEventTypeAnalyzer()])
            .GetAnalyzerDiagnosticsAsync();

        return
        [
            .. diagnostics
                .Where(static diagnostic => diagnostic.Id == DiagnosticDescriptors.UnusedEventTypeId)
                .OrderBy(static diagnostic => diagnostic.Location.SourceSpan.Start)
        ];
    }
}
