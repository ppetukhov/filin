using System.Collections.Immutable;
using System.Globalization;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Filin.Generators.Tests;

public sealed class QueryTagParametersAnalyzerTests
{
    const string Events = """
        [EventType("CourseCreated")]
        [EventTag("tenant:acme")]
        public sealed class CourseCreated
        {
            [EventTag("course")]
            public Guid CourseId { get; init; }
        }

        [EventType("CourseRenamed")]
        public sealed class CourseRenamed(
            [EventTag("course")] Guid CourseId,
            [EventTag("teacher")] Guid TeacherId);

        [EventType("NestedTagged")]
        public sealed class NestedTagged([EventTag("course:sub")] Guid Id);

        [EventType("CustomTagged")]
        public sealed class CustomTagged
        {
            public Tags GetTags() => default;
        }
        """;

    [Fact]
    public async Task MatchingMemberAndFixedTypeTags_ReportNoDiagnostics()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("CourseCreated")]
            [QueryTagParameters("course", "tenant")]
            public sealed class Projector;

            """ + Events;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task AtLeastOneSelectedEventTypeMustContainTheTag()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(1, "CourseCreated", "CourseRenamed")]
            [QueryTagParameters(1, "teacher")]
            [QueryEventTypes(2, "CourseCreated")]
            [QueryTagParameters(2, "teacher")]
            public sealed class Projector;

            """ + Events;

        var diagnostic = Assert.Single(await AnalyzeAsync(source));

        Assert.Equal(DiagnosticDescriptors.UnmatchedQueryTagParameterId, diagnostic.Id);
        Assert.Contains("'teacher'", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.Contains("2", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task FromIsNotCheckedAsEventTag()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(1, "CourseRenamed")]
            [QueryTagParameters(1, "course", From = "old-course")]
            public sealed class Projector;

            """ + Events;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task PrefixMatchingFollowsGeneratedQuerySemantics()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("NestedTagged")]
            [QueryTagParameters("course")]
            [QueryTagParameters("course:sub")]
            public sealed class ValidProjector;

            [QueryEventTypes("NestedTagged")]
            [QueryTagParameters("course:sub:extra")]
            public sealed class InvalidProjector;

            """ + Events;

        var diagnostic = Assert.Single(await AnalyzeAsync(source));

        Assert.Contains("'course:sub:extra'", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task CustomGetTags_SuppressesDiagnostic()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("CustomTagged")]
            [QueryTagParameters("manual")]
            public sealed class Projector;

            """ + Events;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task UnknownEventType_SuppressesCascadingDiagnostic()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("Missing")]
            [QueryTagParameters("course")]
            public sealed class Projector;

            """ + Events;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task MissingQueryEventTypes_SuppressesUnmatchedDiagnostic()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryTagParameters(1, "missing")]
            public sealed class Projector;

            """ + Events;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task EmptyQueryEventTypes_AllowsAnyEventType()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(1)]
            [QueryTagParameters(1, "missing")]
            public sealed class Projector;

            """ + Events;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task DiagnosticLocation_PointsToStringExpression()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("CourseRenamed")]
            [QueryTagParameters(1, new[] { "course", "missing" })]
            public sealed class Projector;

            """ + Events;

        var diagnostic = Assert.Single(await AnalyzeAsync(source));
        var span = diagnostic.Location.SourceSpan;

        Assert.Equal("\"missing\"", source.Substring(span.Start, span.Length));
    }

    [Fact]
    public async Task ConstantsAndNameOf_AreResolved()
    {
        const string source = """
            using Filin;

            namespace Sample;

            public static class TestTags
            {
                public const string Course = "course";
                public const string Missing = "missing";
            }

            [QueryEventTypes("CourseRenamed")]
            [QueryTagParameters(TestTags.Course, nameof(TestTags.Missing))]
            public sealed class Projector;

            """ + Events;

        var diagnostic = Assert.Single(await AnalyzeAsync(source));

        Assert.Contains("'Missing'", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task EventTypesFromReferencedAssembly_AreRecognized()
    {
        const string referencedSource = """
            using System;

            using Filin;

            namespace Contracts;

            [EventType("ExternalEvent")]
            public sealed class ExternalEvent([EventTag("external")] Guid Id);
            """;
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("ExternalEvent")]
            [QueryTagParameters("external", "missing")]
            public sealed class Projector;
            """;
        var reference = QueryTagTestHelper.CreateReference(referencedSource, "Contracts");

        var diagnostic = Assert.Single(await AnalyzeAsync(source, [reference]));

        Assert.Contains("'missing'", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("ru", "[QueryTagParameters] не соответствует тегам событий", "Параметр тега 'missing' не соответствует ни одному [EventTag] у типов событий, выбранных для запроса с идентификатором 1 (по умолчанию 0). Доступные параметры тегов: 'course', 'teacher'. Удалите параметр или добавьте подходящий [EventTag].", "Filin сопоставляет [QueryTagParameters] с тегами, которые могут создавать выбранные типы событий. Параметр, не соответствующий ни одному тегу, не сможет выбрать эти события и сделает границу запроса неэффективной.")]
    [InlineData("en", "[QueryTagParameters] matches no event tag", "Tag parameter 'missing' does not match any [EventTag] on event types selected for query id 1 (the default is 0). Available tag parameters: 'course', 'teacher'. Remove the parameter or add a matching [EventTag].", "Filin matches [QueryTagParameters] against tags that the selected event types can produce. A parameter that matches no tag cannot select those events and makes the query boundary ineffective.")]
    [InlineData("de", "[QueryTagParameters] matches no event tag", "Tag parameter 'missing' does not match any [EventTag] on event types selected for query id 1 (the default is 0). Available tag parameters: 'course', 'teacher'. Remove the parameter or add a matching [EventTag].", "Filin matches [QueryTagParameters] against tags that the selected event types can produce. A parameter that matches no tag cannot select those events and makes the query boundary ineffective.")]
    public async Task Diagnostic_IsLocalizedWithEnglishFallback(
        string cultureName,
        string expectedTitle,
        string expectedMessage,
        string expectedDescription)
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(1, "CourseRenamed")]
            [QueryTagParameters(1, "missing")]
            public sealed class Projector;

            """ + Events;

        var culture = CultureInfo.GetCultureInfo(cultureName);
        var descriptor = DiagnosticDescriptors.UnmatchedQueryTagParameter;
        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(expectedTitle, descriptor.Title.ToString(culture));
        Assert.Equal(expectedMessage, diagnostics.Single().GetMessage(culture));
        Assert.Equal(expectedDescription, descriptor.Description.ToString(culture));
    }

    [Fact]
    public void DiagnosticDescriptor_HasMetadataAndHelpLink()
    {
        var descriptor = DiagnosticDescriptors.UnmatchedQueryTagParameter;
        var invariantCulture = CultureInfo.InvariantCulture;

        Assert.Equal(DiagnosticDescriptors.UnmatchedQueryTagParameterId, descriptor.Id);
        Assert.Equal("Design", descriptor.Category);
        Assert.Equal(DiagnosticSeverity.Warning, descriptor.DefaultSeverity);
        Assert.Equal("https://github.com/ppetukhov/filin/blob/main/docs/en/analyzer-rules.md#filin401", descriptor.HelpLinkUri);
        Assert.EndsWith(".", descriptor.MessageFormat.ToString(invariantCulture), StringComparison.Ordinal);
        Assert.DoesNotContain("{", descriptor.Title.ToString(invariantCulture), StringComparison.Ordinal);
    }

    static Task<ImmutableArray<Diagnostic>> AnalyzeAsync(string source, IEnumerable<MetadataReference>? references = null) =>
        QueryTagTestHelper.AnalyzeAsync(
            source,
            new QueryTagParametersAnalyzer(),
            DiagnosticDescriptors.UnmatchedQueryTagParameterId,
            references);
}

public sealed class QueryTagsAnalyzerTests
{
    const string Events = QueryTagAnalyzerTestsEvents.Source;

    [Fact]
    public async Task FixedAndDynamicEventTags_AreMatched()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("CourseCreated")]
            [QueryTags("tenant:acme", "course:fixed", "course:42")]
            public sealed class Projector;

            """ + Events;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task LiteralTagDoesNotMatchDynamicPropertyTagWithoutValue()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("CourseCreated")]
            [QueryTags("course")]
            public sealed class Projector;

            """ + Events;

        var diagnostic = Assert.Single(await AnalyzeAsync(source));

        Assert.Equal(DiagnosticDescriptors.UnmatchedQueryTagId, diagnostic.Id);
        Assert.Contains("'course'", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task QueryIdIsolation_AndMultipleValues()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(1, "CourseCreated")]
            [QueryTags(1, "teacher:one")]
            [QueryEventTypes(2, "CourseRenamed")]
            [QueryTags(2, "teacher:one", "missing")]
            public sealed class Projector;

            """ + Events;

        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(2, diagnostics.Length);
        Assert.Contains("teacher:one", diagnostics[0].GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.Contains("missing", diagnostics[1].GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task CustomGetTagsAndUnknownEventType_SuppressDiagnostic()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(1, "CustomTagged")]
            [QueryTags(1, "manual")]
            [QueryEventTypes(2, "Missing")]
            [QueryTags(2, "missing")]
            public sealed class Projector;

            """ + Events;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task MissingQueryEventTypes_SuppressesUnmatchedDiagnostic()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryTags(1, "missing")]
            public sealed class Projector;

            """ + Events;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task EmptyQueryEventTypes_AllowsAnyEventType()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(1)]
            [QueryTags(1, "missing")]
            public sealed class Projector;

            """ + Events;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task DiagnosticLocation_PointsToStringExpression()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("CourseCreated")]
            [QueryTags(1, new[] { "course:fixed", "missing" })]
            public sealed class Projector;

            """ + Events;

        var diagnostic = Assert.Single(await AnalyzeAsync(source));
        var span = diagnostic.Location.SourceSpan;

        Assert.Equal("\"missing\"", source.Substring(span.Start, span.Length));
    }

    [Theory]
    [InlineData("ru", "[QueryTags] не соответствует тегам событий", "Тег запроса 'missing' не может быть создан ни одним [EventTag] у типов событий, выбранных для запроса с идентификатором 1 (по умолчанию 0). Доступные теги событий: 'course:*', 'tenant:acme'. Удалите тег или добавьте подходящий [EventTag].", "Filin сравнивает [QueryTags] с полными тегами событий. Литеральный тег должен совпадать с фиксированным [EventTag] типа события или с возможным тегом вида 'tag:value', создаваемым [EventTag] на свойстве или параметре.")]
    [InlineData("en", "[QueryTags] matches no event tag", "Query tag 'missing' cannot be produced by any [EventTag] on event types selected for query id 1 (the default is 0). Available event tags: 'course:*', 'tenant:acme'. Remove the tag or add a matching [EventTag].", "Filin compares [QueryTags] with full event tags. A literal tag must match a fixed [EventTag] on an event type or a possible 'tag:value' tag produced by an [EventTag] on a property or parameter.")]
    [InlineData("de", "[QueryTags] matches no event tag", "Query tag 'missing' cannot be produced by any [EventTag] on event types selected for query id 1 (the default is 0). Available event tags: 'course:*', 'tenant:acme'. Remove the tag or add a matching [EventTag].", "Filin compares [QueryTags] with full event tags. A literal tag must match a fixed [EventTag] on an event type or a possible 'tag:value' tag produced by an [EventTag] on a property or parameter.")]
    public async Task Diagnostic_IsLocalizedWithEnglishFallback(
        string cultureName,
        string expectedTitle,
        string expectedMessage,
        string expectedDescription)
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(1, "CourseCreated")]
            [QueryTags(1, "missing")]
            public sealed class Projector;

            """ + Events;

        var culture = CultureInfo.GetCultureInfo(cultureName);
        var descriptor = DiagnosticDescriptors.UnmatchedQueryTag;
        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(expectedTitle, descriptor.Title.ToString(culture));
        Assert.Equal(expectedMessage, diagnostics.Single().GetMessage(culture));
        Assert.Equal(expectedDescription, descriptor.Description.ToString(culture));
    }

    [Fact]
    public void DiagnosticDescriptor_HasMetadataAndHelpLink()
    {
        var descriptor = DiagnosticDescriptors.UnmatchedQueryTag;
        var invariantCulture = CultureInfo.InvariantCulture;

        Assert.Equal(DiagnosticDescriptors.UnmatchedQueryTagId, descriptor.Id);
        Assert.Equal("Design", descriptor.Category);
        Assert.Equal(DiagnosticSeverity.Warning, descriptor.DefaultSeverity);
        Assert.Equal("https://github.com/ppetukhov/filin/blob/main/docs/en/analyzer-rules.md#filin402", descriptor.HelpLinkUri);
        Assert.EndsWith(".", descriptor.MessageFormat.ToString(invariantCulture), StringComparison.Ordinal);
        Assert.DoesNotContain("{", descriptor.Title.ToString(invariantCulture), StringComparison.Ordinal);
    }

    static Task<ImmutableArray<Diagnostic>> AnalyzeAsync(string source) =>
        QueryTagTestHelper.AnalyzeAsync(
            source,
            new QueryTagsAnalyzer(),
            DiagnosticDescriptors.UnmatchedQueryTagId);
}

static class QueryTagAnalyzerTestsEvents
{
    internal const string Source = """
        [EventType("CourseCreated")]
        [EventTag("tenant:acme")]
        public sealed class CourseCreated
        {
            [EventTag("course")]
            public Guid CourseId { get; init; }
        }

        [EventType("CourseRenamed")]
        public sealed class CourseRenamed(
            [EventTag("course")] Guid CourseId,
            [EventTag("teacher")] Guid TeacherId);

        [EventType("CustomTagged")]
        public sealed class CustomTagged
        {
            public Tags GetTags() => default;
        }
        """;
}
