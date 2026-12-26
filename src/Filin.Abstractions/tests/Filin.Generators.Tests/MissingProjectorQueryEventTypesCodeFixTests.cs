using System.Globalization;

using Filin.CodeFixes;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;

namespace Filin.Generators.Tests;

public sealed class MissingProjectorQueryEventTypesCodeFixTests
{
    const string ProjectorMembers = """
        public static ProjectorId ProjectorId => new("CreateCourse");
        public static bool InMemoryOnly => false;

        public static ProjectionId GetProjectionId(Tags tags) => throw new NotImplementedException();

        public static DcbQuery GetQuery(Tags tags) => throw new NotImplementedException();

        public static CourseState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();

        public static CourseState Project(DcbEventSequenced domainEvent, CourseState state) => throw new NotImplementedException();
        """;

    [Fact]
    public async Task Fix_AddsShortQueryEventTypesAttribute()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            public sealed partial class CreateCourseProjector : IProjector<CourseState>
            {
            //__PROJECTOR_MEMBERS__
            }

            public sealed record CourseState;
            """;

        var result = await ApplyFixAsync(source);
        var normalized = QueryTagTestHelper.NormalizeNewLines(result.Text);

        Assert.Contains("[QueryEventTypes]\npublic sealed partial class CreateCourseProjector", normalized, StringComparison.Ordinal);
        Assert.DoesNotContain("[QueryEventTypes(", normalized, StringComparison.Ordinal);
        Assert.DoesNotContain("[Filin.QueryEventTypes", normalized, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task Fix_UsesQualifiedAttribute_WhenFilinNamespaceIsNotImported()
    {
        const string source = """
            using System;

            namespace Sample;

            public sealed partial class CreateCourseProjector : Filin.IProjector<CourseState>
            {
                public static Filin.ProjectorId ProjectorId => new("CreateCourse");
                public static bool InMemoryOnly => false;

                public static Filin.ProjectionId GetProjectionId(Filin.Tags tags) => throw new NotImplementedException();

                public static Filin.DcbQuery GetQuery(Filin.Tags tags) => throw new NotImplementedException();

                public static CourseState Project(Filin.DcbEventSequenced domainEvent) => throw new NotImplementedException();

                public static CourseState Project(Filin.DcbEventSequenced domainEvent, CourseState state) => throw new NotImplementedException();
            }

            public sealed record CourseState;
            """;

        var result = await ApplyFixAsync(source);

        Assert.Contains("[Filin.QueryEventTypes]\npublic sealed partial class CreateCourseProjector", QueryTagTestHelper.NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task Fix_PreservesDocumentationAndOtherAttributes()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            /// <summary>
            /// Projects courses.
            /// </summary>
            [Projector("CreateCourse")]
            [Obsolete]
            public sealed partial class CreateCourseProjector : IProjector<CourseState>
            {
            //__PROJECTOR_MEMBERS__
            }

            public sealed record CourseState;
            """;

        var result = await ApplyFixAsync(source);
        var normalized = QueryTagTestHelper.NormalizeNewLines(result.Text);

        Assert.Contains(
            "/// Projects courses.\n/// </summary>\n[Projector(\"CreateCourse\")]\n[Obsolete]\n[QueryEventTypes]\npublic sealed partial class CreateCourseProjector",
            normalized,
            StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task Fix_AddsAttributeToDeclarationWithDocumentationAndNoAttributes()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            /// <summary>
            /// Projects courses.
            /// </summary>
            public sealed partial class CreateCourseProjector : IProjector<CourseState>
            {
            //__PROJECTOR_MEMBERS__
            }

            public sealed record CourseState;
            """;

        var result = await ApplyFixAsync(source);
        var normalized = QueryTagTestHelper.NormalizeNewLines(result.Text);

        Assert.Contains(
            "/// Projects courses.\n/// </summary>\n[QueryEventTypes]\npublic sealed partial class CreateCourseProjector",
            normalized,
            StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task FixAll_AddsOneWildcardPerProjector()
    {
        var source = """
            using System;
            using Filin;

            namespace Sample;

            public sealed class FirstProjector : IProjector<CourseState>
            {
            //__PROJECTOR_MEMBERS__
            }

            public sealed class SecondProjector : IProjector<CourseState>
            {
            //__PROJECTOR_MEMBERS__
            }

            public sealed record CourseState;
            """;

        source = source.Replace("//__PROJECTOR_MEMBERS__", ProjectorMembers, StringComparison.Ordinal);

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);

        var result = await QueryTagTestHelper.ApplyFixAllAsync(
            document,
            new MissingProjectorQueryEventTypesAnalyzer(),
            DiagnosticDescriptors.MissingProjectorQueryEventTypesId,
            new MissingProjectorQueryEventTypesCodeFixProvider(),
            FixAllScope.Document,
            MissingProjectorQueryEventTypesCodeFixProvider.AddQueryEventTypesEquivalenceKey);
        var normalized = QueryTagTestHelper.NormalizeNewLines(result.Text);

        Assert.Equal(2, CountOccurrences(normalized, "[QueryEventTypes]"));
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public void FixableDiagnosticIdsAndFixAll_AreConfigured()
    {
        var provider = new MissingProjectorQueryEventTypesCodeFixProvider();
        var analyzer = new MissingProjectorQueryEventTypesAnalyzer();

        Assert.Equal([DiagnosticDescriptors.MissingProjectorQueryEventTypesId], provider.FixableDiagnosticIds);
        Assert.Contains(analyzer.SupportedDiagnostics, static diagnostic => diagnostic.Id == DiagnosticDescriptors.MissingProjectorQueryEventTypesId);
        Assert.Same(WellKnownFixAllProviders.BatchFixer, provider.GetFixAllProvider());
    }

    [Theory]
    [InlineData("ru", "Добавить [QueryEventTypes], чтобы разрешить любой тип события")]
    [InlineData("en", "Add [QueryEventTypes] to allow any event type")]
    [InlineData("de", "Add [QueryEventTypes] to allow any event type")]
    public void FixTitle_IsLocalizedWithEnglishFallback(string cultureName, string expectedTitle)
    {
        var originalCulture = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);

            Assert.Equal(expectedTitle, Localization.AddProjectorQueryEventTypesTitle);
        }
        finally
        {
            CultureInfo.CurrentUICulture = originalCulture;
        }
    }

    static Task<QueryTagTestHelper.FixResult> ApplyFixAsync(string source)
    {
        source = source.Replace("//__PROJECTOR_MEMBERS__", ProjectorMembers, StringComparison.Ordinal);

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);

        return QueryTagTestHelper.ApplyFixAsync(
            document,
            new MissingProjectorQueryEventTypesAnalyzer(),
            DiagnosticDescriptors.MissingProjectorQueryEventTypesId,
            new MissingProjectorQueryEventTypesCodeFixProvider(),
            action => action.EquivalenceKey == MissingProjectorQueryEventTypesCodeFixProvider.AddQueryEventTypesEquivalenceKey);
    }

    static int CountOccurrences(string text, string value)
    {
        var count = 0;
        var index = 0;

        while ((index = text.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += value.Length;
        }

        return count;
    }
}
