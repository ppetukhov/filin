using System.Collections.Immutable;
using System.Globalization;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Filin.Generators.Tests;

public sealed class UnusedCommandQueryEventTagAnalyzerTests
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
    public async Task DynamicTagMatchingQueryTagParameter_ReportsNoDiagnostic()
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
                [EventTag("course")] Guid CourseId) : ICommand<CourseState>;

            """ + State + """

            //__GENERATED__
            public sealed partial record CreateCourse
            {
                public Tags GetTags() => default;
            }
            """;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task DynamicTagWithNarrowerPrefix_ReportsNoDiagnostic()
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
                [EventTag("course:sub")] Guid CourseId) : ICommand<CourseState>;

            """ + State + """

            //__GENERATED__
            public sealed partial record CreateCourse
            {
                public Tags GetTags() => default;
            }
            """;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task DynamicTagWithBroaderPrefix_ReportsDiagnostic()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [QueryTagParameters("course:sub")]
            public sealed class CourseProjector : IProjector<CourseState>
            {
            //__COURSE_PROJECTOR__
            }

            public sealed partial record CreateCourse(
                [EventTag("course")] Guid CourseId) : ICommand<CourseState>;

            """ + State + """

            //__GENERATED__
            public sealed partial record CreateCourse
            {
                public Tags GetTags() => default;
            }
            """;

        var diagnostic = Assert.Single(await AnalyzeAsync(source));

        Assert.Equal(DiagnosticDescriptors.UnusedCommandQueryEventTagId, diagnostic.Id);
        Assert.Equal("\"course\"".Length, diagnostic.Location.SourceSpan.Length);
        Assert.Contains("[EventTag(\"course\")]", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.Contains("Sample.CreateCourse", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.Contains("Sample.CourseProjector", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task FixedTagWithConcreteSourcePrefix_ReportsNoDiagnostic()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [QueryTagParameters("tenant")]
            public sealed class CourseProjector : IProjector<CourseState>
            {
            //__COURSE_PROJECTOR__
            }

            [EventTag("tenant:acme")]
            public sealed partial record CreateCourse : ICommand<CourseState>;

            """ + State + """

            //__GENERATED__
            public sealed partial record CreateCourse
            {
                public Tags GetTags() => default;
            }
            """;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task FixedTagWithoutSuffix_ReportsDiagnostic()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [QueryTagParameters("tenant")]
            public sealed class CourseProjector : IProjector<CourseState>
            {
            //__COURSE_PROJECTOR__
            }

            [EventTag("tenant")]
            public sealed partial record CreateCourse : ICommand<CourseState>;

            """ + State + """

            //__GENERATED__
            public sealed partial record CreateCourse
            {
                public Tags GetTags() => default;
            }
            """;

        var diagnostic = Assert.Single(await AnalyzeAsync(source));

        Assert.Contains("[EventTag(\"tenant\")]", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task QueryTagsIsNotConsideredConsumption()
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

            [EventTag("tenant")]
            public sealed partial record FixedTagCommand : ICommand<CourseState>;

            public sealed partial record CreateCourse(
                [EventTag("course")] Guid CourseId) : ICommand<CourseState>;

            """ + State + """

            //__GENERATED__
            public sealed partial record FixedTagCommand
            {
                public Tags GetTags() => default;
            }

            public sealed partial record CreateCourse
            {
                public Tags GetTags() => default;
            }
            """;

        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(2, diagnostics.Length);
        Assert.All(diagnostics, diagnostic =>
            Assert.Equal(DiagnosticDescriptors.UnusedCommandQueryEventTagId, diagnostic.Id));
    }

    [Fact]
    public async Task FromIsUsedAsSourceTag()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [QueryTagParameters("course", From = "student")]
            public sealed class CourseProjector : IProjector<CourseState>
            {
            //__COURSE_PROJECTOR__
            }

            public sealed partial record Subscribe(
                [EventTag("student")] Guid StudentId,
                [EventTag("course")] Guid CourseId) : ICommand<CourseState>;

            """ + State + """

            //__GENERATED__
            public sealed partial record Subscribe
            {
                public Tags GetTags() => default;
            }
            """;

        var diagnostic = Assert.Single(await AnalyzeAsync(source));

        Assert.Contains("[EventTag(\"course\")]", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task MultipleProjectorsAndQueryIdsAreCombined()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [QueryTagParameters(1, "course")]
            [QueryTagParameters(2, "student")]
            public sealed class FirstProjector : IProjector<CourseState>
            {
            //__COURSE_PROJECTOR__
            }

            [QueryTagParameters("teacher")]
            public sealed class SecondProjector : IProjector<CourseState>
            {
            //__COURSE_PROJECTOR__
            }

            public sealed partial record CreateCourse(
                [EventTag("course")] Guid CourseId,
                [EventTag("student")] Guid StudentId,
                [EventTag("teacher")] Guid TeacherId,
                [EventTag("missing")] Guid MissingId) : ICommand<CourseState>;

            """ + State + """

            //__GENERATED__
            public sealed partial record CreateCourse
            {
                public Tags GetTags() => default;
            }
            """;

        var diagnostic = Assert.Single(await AnalyzeAsync(source));

        Assert.Contains("[EventTag(\"missing\")]", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task QueryImplementationsAreCheckedAsWell()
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

            public sealed partial class GetCourses : IQuery<CourseState>
            {
                [EventTag("course")]
                public Guid CourseId { get; init; }

                [EventTag("missing")]
                public string? Name { get; init; }
            }

            """ + State + """

            //__GENERATED__
            public sealed partial class GetCourses
            {
                public Tags GetTags() => default;
            }
            """;

        var diagnostic = Assert.Single(await AnalyzeAsync(source));

        Assert.Contains("[EventTag(\"missing\")]", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task MissingProjector_SuppressesDiagnostic()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [QueryTagParameters("course")]
            public sealed class OtherProjector : IProjector<OtherState>
            {
                public static ProjectorId ProjectorId => new("Other");
                public static bool InMemoryOnly => false;
                public static ProjectionId GetProjectionId(Tags tags) => throw new NotImplementedException();
                public static DcbQuery GetQuery(Tags tags) => throw new NotImplementedException();
                public static OtherState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
                public static OtherState Project(DcbEventSequenced domainEvent, OtherState state) => throw new NotImplementedException();
            }

            [EventTag("missing")]
            public sealed partial record CreateCourse : ICommand<CourseState>;

            public sealed record OtherState;

            """ + State + """

            //__GENERATED__
            public sealed partial record CreateCourse
            {
                public Tags GetTags() => default;
            }
            """;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task CustomGetTags_SuppressesDiagnostic()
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

            public sealed class CreateCourse : ICommand<CourseState>
            {
                [EventTag("missing")]
                public Guid CourseId { get; init; }

                public Tags GetTags() => default;
            }

            """ + State;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task ConstantsAreResolvedAndTrimmed()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            public static class TagConstants
            {
                public const string Course = " course ";
            }

            [QueryTagParameters("course")]
            public sealed class CourseProjector : IProjector<CourseState>
            {
            //__COURSE_PROJECTOR__
            }

            public sealed partial record CreateCourse(
                [EventTag(TagConstants.Course)] Guid CourseId,
                [EventTag(" missing ")] Guid MissingId) : ICommand<CourseState>;

            """ + State + """

            //__GENERATED__
            public sealed partial record CreateCourse
            {
                public Tags GetTags() => default;
            }
            """;

        var diagnostic = Assert.Single(await AnalyzeAsync(source));

        Assert.Equal("\" missing \"".Length, diagnostic.Location.SourceSpan.Length);
        Assert.Contains("[EventTag(\"missing\")]", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task DiagnosticMetadata_IsConfigured()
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

            """ + State + """

            //__GENERATED__
            public sealed partial record CreateCourse
            {
                public Tags GetTags() => default;
            }
            """;

        var diagnostic = Assert.Single(await AnalyzeAsync(source));
        var descriptor = Assert.Single(new UnusedCommandQueryEventTagAnalyzer().SupportedDiagnostics);

        Assert.Equal(DiagnosticSeverity.Warning, diagnostic.Severity);
        Assert.Equal("Design", diagnostic.Descriptor.Category);
        Assert.Equal(descriptor.HelpLinkUri, diagnostic.Descriptor.HelpLinkUri);
        Assert.Contains("#filin501", descriptor.HelpLinkUri, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("en", "[EventTag] is ignored by the projector")]
    [InlineData("ru", "Тег [EventTag] игнорируется проектором")]
    [InlineData("de", "[EventTag] is ignored by the projector")]
    public void Title_IsLocalizedWithEnglishFallback(string cultureName, string expectedTitle)
    {
        var originalCulture = CultureInfo.CurrentUICulture;

        try
        {
            var culture = CultureInfo.GetCultureInfo(cultureName);
            CultureInfo.CurrentUICulture = culture;

            Assert.Equal(expectedTitle, new UnusedCommandQueryEventTagAnalyzer().SupportedDiagnostics[0].Title.ToString(culture));
        }
        finally
        {
            CultureInfo.CurrentUICulture = originalCulture;
        }
    }

    [Fact]
    public async Task UnusedTag_NamesProjectorUsedTagsAndRelatedQueryTagParameters()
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

            """ + State + """

            //__GENERATED__
            public sealed partial record CreateCourse
            {
                public Tags GetTags() => default;
            }
            """;

        var diagnostic = Assert.Single(await AnalyzeAsync(source));
        var message = diagnostic.GetMessage(CultureInfo.InvariantCulture);

        Assert.Contains("projector 'Sample.CourseProjector'", message, StringComparison.Ordinal);
        Assert.Contains("Used tags: 'course'", message, StringComparison.Ordinal);
        var related = Assert.Single(diagnostic.AdditionalLocations);
        Assert.Contains("QueryTagParameters(\"course\")", source.Substring(related.SourceSpan.Start, related.SourceSpan.Length), StringComparison.Ordinal);
    }

    static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(string source)
    {
        source = source.Replace("//__COURSE_PROJECTOR__", CourseProjectorMembers, StringComparison.Ordinal);

        const string separator = "//__GENERATED__";
        var separatorIndex = source.IndexOf(separator, StringComparison.Ordinal);
        var userSource = separatorIndex >= 0 ? source[..separatorIndex] : source;
        var compilation = GeneratorHarness.CreateCompilation(userSource);

        if (separatorIndex >= 0)
        {
            var generatedSource = "// <auto-generated/>\nusing Filin;\nnamespace Sample;\n" + source[(separatorIndex + separator.Length)..];
            var generatedTree = CSharpSyntaxTree.ParseText(
                generatedSource,
                new CSharpParseOptions(LanguageVersion.Preview));
            compilation = compilation.AddSyntaxTrees(generatedTree);
        }

        Assert.Empty(compilation.GetDiagnostics().Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));

        var diagnostics = await compilation
            .WithAnalyzers([new UnusedCommandQueryEventTagAnalyzer()])
            .GetAnalyzerDiagnosticsAsync();

        return
        [
            .. diagnostics
                .Where(static diagnostic => string.Equals(
                    diagnostic.Id,
                    DiagnosticDescriptors.UnusedCommandQueryEventTagId,
                    StringComparison.Ordinal))
                .OrderBy(static diagnostic => diagnostic.Location.SourceSpan.Start)
        ];
    }
}
