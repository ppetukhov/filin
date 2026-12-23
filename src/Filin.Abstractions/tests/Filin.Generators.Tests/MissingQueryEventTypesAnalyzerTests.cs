using System.Collections.Immutable;
using System.Globalization;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Filin.Generators.Tests;

public sealed class MissingQueryEventTypesAnalyzerTests
{
    [Fact]
    public async Task QueryTagsWithoutMatchingQueryEventTypes_ReportsDiagnostic()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryTags(7, "course")]
            public sealed class Projector;
            """;

        var diagnostic = Assert.Single(await AnalyzeAsync(source));

        Assert.Equal(DiagnosticDescriptors.MissingQueryEventTypesId, diagnostic.Id);
        Assert.Contains("'[QueryTags]'", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.Contains("7", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.Contains("'Projector'", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task QueryTagParametersWithDefaultQueryIdWithoutQueryEventTypes_ReportsDiagnostic()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryTagParameters("course")]
            public sealed class Projector;
            """;

        var diagnostic = Assert.Single(await AnalyzeAsync(source));

        Assert.Equal(DiagnosticDescriptors.MissingQueryEventTypesId, diagnostic.Id);
        Assert.Contains("'[QueryTagParameters]'", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task MatchingQueryEventTypes_ReportsNoDiagnostic()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(1, "CourseCreated")]
            [QueryTags(1, "course")]
            [QueryTagParameters(1, "course")]
            public sealed class Projector;
            """;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task EmptyQueryEventTypes_MeansAnyEventTypeAndReportsNoDiagnostic()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(1)]
            [QueryTags(1, "anything")]
            [QueryTagParameters(1, "anything")]
            public sealed class Projector;
            """;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task QueryEventTypesOnAnotherPartialDeclaration_IsRecognized()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(1)]
            public sealed partial class Projector;

            [QueryTags(1, "course")]
            public sealed partial class Projector;
            """;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task QueryEventTypesWithInvalidNames_StillCountsAsDeclaration()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(1, "Missing")]
            [QueryTags(1, "course")]
            public sealed class Projector;
            """;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Theory]
    [InlineData("ru", "У атрибута запроса нет соответствующих типов событий", "'[QueryTags]' использует идентификатор запроса 1, но у типа 'Projector' нет атрибута [QueryEventTypes] с таким идентификатором. Удалите атрибут, измените идентификатор запроса или добавьте пустой атрибут [QueryEventTypes], чтобы разрешить любой тип события.", "[QueryTags] и [QueryTagParameters] относятся к объявлению запроса, которое определяется идентификатором запроса. Без соответствующего атрибута [QueryEventTypes] у запроса нет объявленного набора типов событий; пустой список в [QueryEventTypes] означает, что разрешён любой тип события.")]
    [InlineData("en", "Query attribute has no matching event types", "'[QueryTags]' uses query identifier 1, but type 'Projector' has no [QueryEventTypes] attribute with that identifier. Remove the attribute, change the query identifier, or add an empty [QueryEventTypes] attribute to allow any event type.", "[QueryTags] and [QueryTagParameters] belong to a query declaration identified by a query identifier. Without a matching [QueryEventTypes] attribute, the query has no declared event type selection; an empty [QueryEventTypes] list declares that any event type is allowed.")]
    [InlineData("de", "Query attribute has no matching event types", "'[QueryTags]' uses query identifier 1, but type 'Projector' has no [QueryEventTypes] attribute with that identifier. Remove the attribute, change the query identifier, or add an empty [QueryEventTypes] attribute to allow any event type.", "[QueryTags] and [QueryTagParameters] belong to a query declaration identified by a query identifier. Without a matching [QueryEventTypes] attribute, the query has no declared event type selection; an empty [QueryEventTypes] list declares that any event type is allowed.")]
    public async Task Diagnostic_IsLocalizedWithEnglishFallback(
        string cultureName,
        string expectedTitle,
        string expectedMessage,
        string expectedDescription)
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryTags(1, "course")]
            public sealed class Projector;
            """;

        var culture = CultureInfo.GetCultureInfo(cultureName);
        var descriptor = DiagnosticDescriptors.MissingQueryEventTypes;
        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(expectedTitle, descriptor.Title.ToString(culture));
        Assert.Equal(expectedMessage, diagnostics.Single().GetMessage(culture));
        Assert.Equal(expectedDescription, descriptor.Description.ToString(culture));
    }

    [Fact]
    public void DiagnosticDescriptor_HasMetadataAndHelpLink()
    {
        var descriptor = DiagnosticDescriptors.MissingQueryEventTypes;
        var invariantCulture = CultureInfo.InvariantCulture;

        Assert.Equal(DiagnosticDescriptors.MissingQueryEventTypesId, descriptor.Id);
        Assert.Equal("Usage", descriptor.Category);
        Assert.Equal(DiagnosticSeverity.Warning, descriptor.DefaultSeverity);
        Assert.Equal("https://github.com/ppetukhov/filin/blob/main/docs/en/analyzer-rules.md#filin012", descriptor.HelpLinkUri);
        Assert.EndsWith(".", descriptor.MessageFormat.ToString(invariantCulture), StringComparison.Ordinal);
        Assert.DoesNotContain("{", descriptor.Title.ToString(invariantCulture), StringComparison.Ordinal);
    }

    static Task<ImmutableArray<Diagnostic>> AnalyzeAsync(string source) =>
        QueryTagTestHelper.AnalyzeAsync(
            source,
            new MissingQueryEventTypesAnalyzer(),
            DiagnosticDescriptors.MissingQueryEventTypesId);
}
