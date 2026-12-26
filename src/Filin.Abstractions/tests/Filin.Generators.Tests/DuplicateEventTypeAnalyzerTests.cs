using System.Collections.Immutable;
using System.Globalization;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Filin.Generators.Tests;

public sealed class DuplicateEventTypeAnalyzerTests
{
    [Fact]
    public async Task UniqueNamesAndVersions_ReportNoDiagnostics()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("CourseCreated")]
            public sealed class CourseCreated;

            [EventType("CourseCreated", 1)]
            public sealed class CourseCreatedV1;

            [EventType("CourseRenamed")]
            public sealed class CourseRenamed;
            """;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task DuplicateCanonicalNames_ReportEachDeclaration()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("SameEvent")]
            public sealed class FirstEvent;

            [EventType("SameEvent")]
            public sealed class SecondEvent;

            [EventType("SameEvent", 1)]
            public sealed class ThirdEvent;
            """;

        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(2, diagnostics.Length);
        Assert.All(diagnostics, static diagnostic =>
        {
            Assert.Equal(DiagnosticDescriptors.DuplicateEventTypeId, diagnostic.Id);
            Assert.Equal(DiagnosticSeverity.Warning, diagnostic.Severity);
            Assert.Contains("'SameEvent'", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        });
        Assert.Equal(
            ["EventType(\"SameEvent\")", "EventType(\"SameEvent\")"],
            diagnostics.Select(static diagnostic => source.Substring(diagnostic.Location.SourceSpan.Start, diagnostic.Location.SourceSpan.Length)).ToArray());
    }

    [Fact]
    public async Task ExplicitZeroVersion_DuplicatesVersionlessDeclaration()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("SameEvent")]
            public sealed class FirstEvent;

            [EventType("SameEvent", 0)]
            public sealed class SecondEvent;
            """;

        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(2, diagnostics.Length);
        Assert.All(diagnostics, static diagnostic =>
            Assert.Contains("'SameEvent'", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal));
    }

    [Fact]
    public async Task VersionedDuplicates_ReportCanonicalName()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("SameEvent", 2)]
            public sealed class FirstEvent;

            [EventType("SameEvent", 2)]
            public sealed class SecondEvent;
            """;

        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(2, diagnostics.Length);
        Assert.All(diagnostics, static diagnostic =>
            Assert.Contains("'SameEvent@2'", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal));
    }

    [Fact]
    public async Task ConstantsAndNamedArguments_AreResolved()
    {
        const string source = """
            using Filin;

            namespace Sample;

            public static class Names
            {
                public const string Event = "SameEvent";
                public const uint Version = 1;
            }

            [EventType(Names.Event, Names.Version)]
            public sealed class FirstEvent;

            [EventType(eventType: "SameEvent", version: 1)]
            public sealed class SecondEvent;
            """;

        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(2, diagnostics.Length);
        Assert.All(diagnostics, static diagnostic =>
            Assert.Contains("'SameEvent@1'", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal));
    }

    [Fact]
    public async Task ReferencedAssemblyDuplicate_ReportsOnlyLocalDeclaration()
    {
        const string referencedSource = """
            using Filin;

            namespace Contracts;

            [EventType("SharedEvent", 1)]
            public sealed class SharedEvent;
            """;
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("SharedEvent", 1)]
            public sealed class LocalSharedEvent;
            """;
        var reference = CreateReference(referencedSource, "Contracts");

        var diagnostic = Assert.Single(await AnalyzeAsync(source, [reference]));

        Assert.Contains("'SharedEvent@1'", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.Equal("EventType(\"SharedEvent\", 1)", source.Substring(diagnostic.Location.SourceSpan.Start, diagnostic.Location.SourceSpan.Length));
    }

    [Fact]
    public async Task DuplicatesOnlyInReferencedAssemblies_ReportNoDiagnostics()
    {
        const string referencedSource = """
            using Filin;

            namespace Contracts;

            [EventType("SharedEvent")]
            public sealed class FirstSharedEvent;

            [EventType("SharedEvent")]
            public sealed class SecondSharedEvent;
            """;
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("LocalEvent")]
            public sealed class LocalEvent;
            """;
        var reference = CreateReference(referencedSource, "Contracts");

        Assert.Empty(await AnalyzeAsync(source, [reference]));
    }

    [Fact]
    public async Task InvalidEventTypeNames_AreIgnored()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("")]
            public sealed class EmptyEvent;

            [EventType("Bad\tName")]
            public sealed class FirstInvalidEvent;

            [EventType("Bad\tName")]
            public sealed class SecondInvalidEvent;

            [EventType("Versioned@1")]
            public sealed class FirstInvalidVersionSuffixEvent;

            [EventType("Versioned@1")]
            public sealed class SecondInvalidVersionSuffixEvent;
            """;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task VersionSuffixWithExplicitVersion_IsValidAndCanBeDuplicate()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("Known@1", 0)]
            public sealed class FirstEvent;

            [EventType("Known@1", 0)]
            public sealed class SecondEvent;
            """;

        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(2, diagnostics.Length);
        Assert.All(diagnostics, static diagnostic =>
            Assert.Equal(DiagnosticDescriptors.DuplicateEventTypeId, diagnostic.Id));
    }

    [Theory]
    [InlineData("ru", "Дублирующийся тип события", "Тип события 'SameEvent' объявлен более одного раза. Увеличьте версию этого объявления до 1 или удалите дублирующий атрибут [EventType].", "EventTypeAttribute определяет события по имени и версии, и их сочетание должно быть уникальным в пределах домена. Повторные объявления с одним каноническим именем делают полезную нагрузку событий неоднозначной; увеличьте версию одного объявления, чтобы каждый тип события был уникальным.")]
    [InlineData("en", "Duplicate event type name and version", "Event type 'SameEvent' is declared more than once. Increase this declaration to version 1 or remove the duplicate [EventType] attribute.", "EventTypeAttribute identifies events by their name and version, and the combination must be unique within the domain. Duplicate declarations with the same canonical name make event payloads ambiguous; increase the version of one declaration so each event type is unique.")]
    [InlineData("de", "Duplicate event type name and version", "Event type 'SameEvent' is declared more than once. Increase this declaration to version 1 or remove the duplicate [EventType] attribute.", "EventTypeAttribute identifies events by their name and version, and the combination must be unique within the domain. Duplicate declarations with the same canonical name make event payloads ambiguous; increase the version of one declaration so each event type is unique.")]
    public async Task Diagnostic_IsLocalizedWithEnglishFallback(
        string cultureName,
        string expectedTitle,
        string expectedMessage,
        string expectedDescription)
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("SameEvent")]
            public sealed class FirstEvent;

            [EventType("SameEvent")]
            public sealed class SecondEvent;
            """;

        var culture = CultureInfo.GetCultureInfo(cultureName);
        var descriptor = DiagnosticDescriptors.DuplicateEventType;
        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(expectedTitle, descriptor.Title.ToString(culture));
        Assert.All(diagnostics, diagnostic => Assert.Equal(expectedMessage, diagnostic.GetMessage(culture)));
        Assert.Equal(expectedDescription, descriptor.Description.ToString(culture));
    }

    [Fact]
    public void DiagnosticDescriptor_HasMetadataAndHelpLink()
    {
        var descriptor = DiagnosticDescriptors.DuplicateEventType;
        var invariantCulture = CultureInfo.InvariantCulture;

        Assert.Equal(DiagnosticDescriptors.DuplicateEventTypeId, descriptor.Id);
        Assert.Equal("Design", descriptor.Category);
        Assert.Equal(DiagnosticSeverity.Warning, descriptor.DefaultSeverity);
        Assert.Equal("https://github.com/ppetukhov/filin/blob/main/docs/en/analyzer-rules.md#filin304", descriptor.HelpLinkUri);
        Assert.EndsWith(".", descriptor.MessageFormat.ToString(invariantCulture), StringComparison.Ordinal);
        Assert.DoesNotContain("{", descriptor.Title.ToString(invariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task DuplicateDeclaration_ReportsRelatedDeclarationLocation()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("SameEvent")]
            public sealed class FirstEvent;

            [EventType("SameEvent")]
            public sealed class SecondEvent;
            """;

        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(2, diagnostics.Length);
        Assert.Contains("FirstEvent", source.Substring(
            diagnostics[1].AdditionalLocations.Single().SourceSpan.Start,
            diagnostics[1].AdditionalLocations.Single().SourceSpan.Length), StringComparison.Ordinal);
        Assert.Contains("SecondEvent", source.Substring(
            diagnostics[0].AdditionalLocations.Single().SourceSpan.Start,
            diagnostics[0].AdditionalLocations.Single().SourceSpan.Length), StringComparison.Ordinal);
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
            .WithAnalyzers([new DuplicateEventTypeAnalyzer()])
            .GetAnalyzerDiagnosticsAsync();

        return
        [
            .. diagnostics
                .Where(static diagnostic => diagnostic.Id == DiagnosticDescriptors.DuplicateEventTypeId)
                .OrderBy(static diagnostic => diagnostic.Location.SourceSpan.Start)
        ];
    }
}
