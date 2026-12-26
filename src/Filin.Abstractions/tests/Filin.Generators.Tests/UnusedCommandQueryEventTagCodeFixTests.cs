using System.Globalization;

using Filin.CodeFixes;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;

namespace Filin.Generators.Tests;

public sealed class UnusedCommandQueryEventTagCodeFixTests
{
    const string CourseProjectorMembers = """
        public static ProjectorId ProjectorId => new("Projector");
        public static bool InMemoryOnly => false;
        public static ProjectionId GetProjectionId(Tags tags) => throw new NotImplementedException();
        public static DcbQuery GetQuery(Tags tags) => throw new NotImplementedException();
        public static CourseState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
        public static CourseState Project(DcbEventSequenced domainEvent, CourseState state) => throw new NotImplementedException();
        """;

    const string State = """
        public sealed record CourseState;
        """;

    [Fact]
    public async Task RemovePropertyTag_RemovesAttributeAndPreservesOtherAttributes()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [QueryTagParameters("course")]
            public sealed class CourseProjector : IProjector<CourseState>
            {
            //__COURSE_PROJECTOR__
            }

            public sealed partial class CreateCourse : ICommand<CourseState>
            {
                [EventTag("missing")]
                [Obsolete]
                public Guid CourseId { get; init; }
            }

            """ + State;

        const string generated = """
            public sealed partial class CreateCourse
            {
                public Tags GetTags() => default;
            }
            """;

        var result = await ApplyFixAsync(
            source,
            generated,
            static action => action.EquivalenceKey == UnusedCommandQueryEventTagCodeFixProvider.RemoveEventTagEquivalenceKey);
        var normalized = QueryTagTestHelper.NormalizeNewLines(result.Text);

        Assert.DoesNotContain("[EventTag", normalized, StringComparison.Ordinal);
        Assert.Contains("[Obsolete]\n    public Guid CourseId", normalized, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task RemoveOneAttributeFromSameList_KeepsRemainingAttribute()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [QueryTagParameters("course")]
            public sealed class CourseProjector : IProjector<CourseState>
            {
            //__COURSE_PROJECTOR__
            }

            public sealed partial class CreateCourse : ICommand<CourseState>
            {
                [EventTag("missing"), Obsolete]
                public Guid CourseId { get; init; }
            }

            """ + State;

        const string generated = """
            public sealed partial class CreateCourse
            {
                public Tags GetTags() => default;
            }
            """;

        var result = await ApplyFixAsync(
            source,
            generated,
            static action => action.EquivalenceKey == UnusedCommandQueryEventTagCodeFixProvider.RemoveEventTagEquivalenceKey);
        var normalized = QueryTagTestHelper.NormalizeNewLines(result.Text);

        Assert.DoesNotContain("EventTag", normalized, StringComparison.Ordinal);
        Assert.Contains("[Obsolete]", normalized, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task RemoveRecordParameterTag_RemovesAttributeFromParameter()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [QueryTagParameters("course")]
            public sealed class CourseProjector : IProjector<CourseState>
            {
            //__COURSE_PROJECTOR__
            }

            public sealed partial record CreateCourse(
                [EventTag("missing")] Guid CourseId) : ICommand<CourseState>;

            """ + State;

        const string generated = """
            public sealed partial record CreateCourse
            {
                public Tags GetTags() => default;
            }
            """;

        var result = await ApplyFixAsync(
            source,
            generated,
            static action => action.EquivalenceKey == UnusedCommandQueryEventTagCodeFixProvider.RemoveEventTagEquivalenceKey);
        var normalized = QueryTagTestHelper.NormalizeNewLines(result.Text);

        Assert.DoesNotContain("[EventTag", normalized, StringComparison.Ordinal);
        Assert.Contains("CreateCourse(\n    Guid CourseId)", normalized, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task RemoveFixedTypeTag_PreservesDocumentationAndOtherAttributes()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [QueryTagParameters("course")]
            public sealed class CourseProjector : IProjector<CourseState>
            {
            //__COURSE_PROJECTOR__
            }

            /// <summary>
            /// Creates a course.
            /// </summary>
            [Obsolete]
            [EventTag("missing")]
            public sealed partial record CreateCourse : ICommand<CourseState>;

            """ + State;

        const string generated = """
            public sealed partial record CreateCourse
            {
                public Tags GetTags() => default;
            }
            """;

        var result = await ApplyFixAsync(
            source,
            generated,
            static action => action.EquivalenceKey == UnusedCommandQueryEventTagCodeFixProvider.RemoveEventTagEquivalenceKey);
        var normalized = QueryTagTestHelper.NormalizeNewLines(result.Text);

        Assert.DoesNotContain("[EventTag", normalized, StringComparison.Ordinal);
        Assert.Contains(
            "/// Creates a course.\n/// </summary>\n[Obsolete]\npublic sealed partial record CreateCourse",
            normalized,
            StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task ReplaceDynamicTag_OffersSortedSourceTagsAndReplacesValue()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [QueryTagParameters("student")]
            [QueryTagParameters("course", From = "legacy")]
            public sealed class CourseProjector : IProjector<CourseState>
            {
            //__COURSE_PROJECTOR__
            }

            public sealed partial class CreateCourse : ICommand<CourseState>
            {
                [EventTag("missing")]
                public Guid CourseId { get; init; }
            }

            """ + State;

        const string generated = """
            public sealed partial class CreateCourse
            {
                public Tags GetTags() => default;
            }
            """;

        var result = await ApplyFixAsync(
            source,
            generated,
            static action => action.EquivalenceKey == UnusedCommandQueryEventTagCodeFixProvider.ReplaceEventTagEquivalenceKeyPrefix + "student");
        var normalized = QueryTagTestHelper.NormalizeNewLines(result.Text);

        Assert.Contains("[EventTag(\"student\")]", normalized, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task ReplaceDynamicTag_RegistersRemoveAndEachUniqueSourceTag()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [QueryTagParameters("student")]
            [QueryTagParameters("course", From = "legacy")]
            public sealed class CourseProjector : IProjector<CourseState>
            {
            //__COURSE_PROJECTOR__
            }

            public sealed partial class CreateCourse : ICommand<CourseState>
            {
                [EventTag("missing")]
                public Guid CourseId { get; init; }
            }

            """ + State;

        const string generated = """
            public sealed partial class CreateCourse
            {
                public Tags GetTags() => default;
            }
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source, generated);
        var diagnostics = await QueryTagTestHelper.GetDiagnosticsAsync(
            document,
            new UnusedCommandQueryEventTagAnalyzer(),
            DiagnosticDescriptors.UnusedCommandQueryEventTagId);
        var actions = await QueryTagTestHelper.GetActionsAsync(
            document,
            Assert.Single(diagnostics),
            new UnusedCommandQueryEventTagCodeFixProvider());

        Assert.Equal(
            [
                UnusedCommandQueryEventTagCodeFixProvider.RemoveEventTagEquivalenceKey,
                UnusedCommandQueryEventTagCodeFixProvider.ReplaceEventTagEquivalenceKeyPrefix + "legacy",
                UnusedCommandQueryEventTagCodeFixProvider.ReplaceEventTagEquivalenceKeyPrefix + "student"
            ],
            actions.Select(static action => action.EquivalenceKey).ToArray());
    }

    [Fact]
    public async Task FixedTypeTag_OffersOnlyRemoval()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [QueryTagParameters("course")]
            public sealed class CourseProjector : IProjector<CourseState>
            {
            //__COURSE_PROJECTOR__
            }

            [EventTag("missing")]
            public sealed partial record CreateCourse : ICommand<CourseState>;

            """ + State;

        const string generated = """
            public sealed partial record CreateCourse
            {
                public Tags GetTags() => default;
            }
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source, generated);
        var diagnostics = await QueryTagTestHelper.GetDiagnosticsAsync(
            document,
            new UnusedCommandQueryEventTagAnalyzer(),
            DiagnosticDescriptors.UnusedCommandQueryEventTagId);
        var actions = await QueryTagTestHelper.GetActionsAsync(
            document,
            Assert.Single(diagnostics),
            new UnusedCommandQueryEventTagCodeFixProvider());

        var action = Assert.Single(actions);
        Assert.Equal(UnusedCommandQueryEventTagCodeFixProvider.RemoveEventTagEquivalenceKey, action.EquivalenceKey);
    }

    [Fact]
    public async Task QueryTagsOnly_OffersOnlyRemoval()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [QueryTags("course")]
            public sealed class CourseProjector : IProjector<CourseState>
            {
            //__COURSE_PROJECTOR__
            }

            public sealed partial class CreateCourse : ICommand<CourseState>
            {
                [EventTag("course")]
                public Guid CourseId { get; init; }
            }

            """ + State;

        const string generated = """
            public sealed partial class CreateCourse
            {
                public Tags GetTags() => default;
            }
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source, generated);
        var diagnostics = await QueryTagTestHelper.GetDiagnosticsAsync(
            document,
            new UnusedCommandQueryEventTagAnalyzer(),
            DiagnosticDescriptors.UnusedCommandQueryEventTagId);
        var actions = await QueryTagTestHelper.GetActionsAsync(
            document,
            Assert.Single(diagnostics),
            new UnusedCommandQueryEventTagCodeFixProvider());

        var action = Assert.Single(actions);
        Assert.Equal(UnusedCommandQueryEventTagCodeFixProvider.RemoveEventTagEquivalenceKey, action.EquivalenceKey);
    }

    [Fact]
    public async Task FixAll_RemovesUnusedTagsAcrossDocument()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [QueryTagParameters("course")]
            public sealed class CourseProjector : IProjector<CourseState>
            {
            //__COURSE_PROJECTOR__
            }

            public sealed partial class CreateCourse : ICommand<CourseState>
            {
                [EventTag("first")]
                public Guid CourseId { get; init; }
            }

            public sealed partial class RenameCourse : ICommand<CourseState>
            {
                [EventTag("second")]
                public Guid CourseId { get; init; }
            }

            """ + State;

        const string generated = """
            public sealed partial class CreateCourse
            {
                public Tags GetTags() => default;
            }

            public sealed partial class RenameCourse
            {
                public Tags GetTags() => default;
            }
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source, generated);

        var result = await QueryTagTestHelper.ApplyFixAllAsync(
            document,
            new UnusedCommandQueryEventTagAnalyzer(),
            DiagnosticDescriptors.UnusedCommandQueryEventTagId,
            new UnusedCommandQueryEventTagCodeFixProvider(),
            FixAllScope.Document,
            UnusedCommandQueryEventTagCodeFixProvider.RemoveEventTagEquivalenceKey);

        Assert.DoesNotContain("[EventTag", result.Text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public void FixableDiagnosticIdsAndFixAll_AreConfigured()
    {
        var provider = new UnusedCommandQueryEventTagCodeFixProvider();
        var analyzer = new UnusedCommandQueryEventTagAnalyzer();

        Assert.Equal([DiagnosticDescriptors.UnusedCommandQueryEventTagId], provider.FixableDiagnosticIds);
        Assert.Contains(analyzer.SupportedDiagnostics, static diagnostic => diagnostic.Id == DiagnosticDescriptors.UnusedCommandQueryEventTagId);
        Assert.Same(WellKnownFixAllProviders.BatchFixer, provider.GetFixAllProvider());
    }

    [Theory]
    [InlineData("ru", "Удалить атрибут [EventTag]")]
    [InlineData("en", "Remove [EventTag] attribute")]
    [InlineData("de", "Remove [EventTag] attribute")]
    public void RemoveTitle_IsLocalizedWithEnglishFallback(string cultureName, string expectedTitle)
    {
        var originalCulture = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);

            Assert.Equal(expectedTitle, Localization.RemoveEventTagTitle);
        }
        finally
        {
            CultureInfo.CurrentUICulture = originalCulture;
        }
    }

    [Theory]
    [InlineData("ru", "Использовать тег проектора 'course'")]
    [InlineData("en", "Use projector tag 'course'")]
    [InlineData("de", "Use projector tag 'course'")]
    public void ReplaceTitle_IsLocalizedWithEnglishFallback(string cultureName, string expectedTitle)
    {
        var originalCulture = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);

            Assert.Equal(expectedTitle, Localization.GetReplaceEventTagTitle("course"));
        }
        finally
        {
            CultureInfo.CurrentUICulture = originalCulture;
        }
    }

    static Document CreateDocument(AdhocWorkspace workspace, string source, string generatedSource)
    {
        source = source.Replace("//__COURSE_PROJECTOR__", CourseProjectorMembers, StringComparison.Ordinal);

        return QueryTagTestHelper.CreateDocument(workspace, source, generatedSource);
    }

    static async Task<QueryTagTestHelper.FixResult> ApplyFixAsync(
        string source,
        string generatedSource,
        Func<CodeAction, bool> actionSelector)
    {
        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source, generatedSource);

        return await QueryTagTestHelper.ApplyFixAsync(
            document,
            new UnusedCommandQueryEventTagAnalyzer(),
            DiagnosticDescriptors.UnusedCommandQueryEventTagId,
            new UnusedCommandQueryEventTagCodeFixProvider(),
            actionSelector);
    }
}
