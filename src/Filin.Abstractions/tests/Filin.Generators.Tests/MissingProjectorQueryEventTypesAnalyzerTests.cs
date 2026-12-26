using System.Collections.Immutable;
using System.Globalization;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Filin.Generators.Tests;

public sealed class MissingProjectorQueryEventTypesAnalyzerTests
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
    public async Task ClassWithoutQueryEventTypes_ReportsDiagnostic()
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

        var diagnostics = await AnalyzeAsync(source);

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal(DiagnosticDescriptors.MissingProjectorQueryEventTypesId, diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Warning, diagnostic.Severity);
        Assert.Equal(5, diagnostic.Location.GetLineSpan().StartLinePosition.Line);
        Assert.Contains("Sample.CreateCourseProjector", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ClassWithQueryEventTypes_ReportsNoDiagnostic()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [QueryEventTypes("CourseCreated")]
            public sealed partial class CreateCourseProjector : IProjector<CourseState>
            {
            //__PROJECTOR_MEMBERS__
            }

            public sealed record CourseState;
            """;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task ClassWithEmptyQueryEventTypes_ReportsNoDiagnostic()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [QueryEventTypes]
            public sealed partial class CreateCourseProjector : IProjector<CourseState>
            {
            //__PROJECTOR_MEMBERS__
            }

            public sealed record CourseState;
            """;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task ClassWithExplicitDefaultQueryEventTypes_ReportsNoDiagnostic()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [QueryEventTypes(0)]
            public sealed partial class CreateCourseProjector : IProjector<CourseState>
            {
            //__PROJECTOR_MEMBERS__
            }

            public sealed record CourseState;
            """;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task QueryEventTypesOnAnotherPartialDeclaration_ReportsNoDiagnostic()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            public sealed partial class CreateCourseProjector : IProjector<CourseState>
            {
            //__PROJECTOR_MEMBERS__
            }

            [QueryEventTypes]
            public sealed partial class CreateCourseProjector;

            public sealed record CourseState;
            """;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task StructAndRecordWithoutQueryEventTypes_ReportDiagnostics()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            public readonly struct StructProjector : IProjector<CourseState>
            {
            //__PROJECTOR_MEMBERS__
            }

            public sealed record RecordProjector : IProjector<CourseState>
            {
            //__PROJECTOR_MEMBERS__
            }

            public sealed record CourseState;
            """;

        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(2, diagnostics.Length);
        Assert.All(diagnostics, diagnostic => Assert.Equal(DiagnosticDescriptors.MissingProjectorQueryEventTypesId, diagnostic.Id));
    }

    [Fact]
    public async Task InterfaceDerivedFromIProjector_ReportsNoDiagnostic()
    {
        const string source = """
            using Filin;

            namespace Sample;

            public interface ICustomProjector : IProjector<CourseState>;

            public sealed record CourseState;
            """;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task ClassImplementingDerivedInterface_ReportsDiagnostic()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            public interface ICustomProjector : IProjector<CourseState>;

            public sealed class CreateCourseProjector : ICustomProjector
            {
            //__PROJECTOR_MEMBERS__
            }

            public sealed record CourseState;
            """;

        var diagnostics = await AnalyzeAsync(source);

        Assert.Single(diagnostics);
    }

    [Fact]
    public async Task NonProjectorWithoutQueryEventTypes_ReportsNoDiagnostic()
    {
        const string source = """
            namespace Sample;

            public sealed class NotAProjector;
            """;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task ForeignQueryEventTypesAttribute_DoesNotSuppressDiagnostic()
    {
        const string source = """
            using System;
            using Filin;

            namespace Other
            {
                [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = true)]
                public sealed class QueryEventTypesAttribute(params string[] eventTypes) : Attribute
                {
                    public string[] EventTypes => eventTypes;
                }
            }

            namespace Sample
            {
                [Other.QueryEventTypes]
                public sealed partial class CreateCourseProjector : IProjector<CourseState>
                {
                //__PROJECTOR_MEMBERS__
                }

                public sealed record CourseState;
            }
            """;

        var diagnostics = await AnalyzeAsync(source);

        Assert.Single(diagnostics);
    }

    [Fact]
    public async Task QueryEventTypesWithInvalidValues_StillCountsAsDeclaration()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [QueryEventTypes("   ")]
            public sealed partial class CreateCourseProjector : IProjector<CourseState>
            {
            //__PROJECTOR_MEMBERS__
            }

            public sealed record CourseState;
            """;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task QueryTagsWithNonDefaultQueryId_ReportsNoDiagnostic()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [QueryTags(1, "course")]
            public sealed partial class CreateCourseProjector : IProjector<CourseState>
            {
            //__PROJECTOR_MEMBERS__
            }

            public sealed record CourseState;
            """;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task QueryTagParametersWithNonDefaultQueryId_ReportsNoDiagnostic()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [QueryTagParameters(1, "course")]
            public sealed partial class CreateCourseProjector : IProjector<CourseState>
            {
            //__PROJECTOR_MEMBERS__
            }

            public sealed record CourseState;
            """;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task QueryTagsWithDefaultQueryId_ReportsDiagnostic()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [QueryTags("course")]
            public sealed partial class CreateCourseProjector : IProjector<CourseState>
            {
            //__PROJECTOR_MEMBERS__
            }

            public sealed record CourseState;
            """;

        await Task.Yield();
        Assert.Single(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task PartialClassWithoutAttribute_ReportsSingleDiagnostic()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            public sealed partial class CreateCourseProjector : IProjector<CourseState>
            {
            //__PROJECTOR_MEMBERS__
            }

            public sealed partial class CreateCourseProjector
            {
                private const int Marker = 1;
            }

            public sealed record CourseState;
            """;

        Assert.Single(await AnalyzeAsync(source));
    }

    [Theory]
    [InlineData("ru", "Проектор требует [QueryEventTypes]", "Тип 'Sample.CreateCourseProjector' реализует Filin.IProjector<TState>, но не имеет атрибута [QueryEventTypes]. Добавьте пустой [QueryEventTypes], чтобы разрешить любой тип события.", "[QueryEventTypes] определяет, какие типы событий выбирает запрос проектора. Без [QueryEventTypes] у проектора нет объявленного набора типов событий; пустой атрибут [QueryEventTypes] разрешает любой тип события.")]
    [InlineData("en", "Projector is missing [QueryEventTypes]", "Type 'Sample.CreateCourseProjector' implements Filin.IProjector<TState> but has no [QueryEventTypes]. Add an empty [QueryEventTypes] to allow any event type.", "[QueryEventTypes] declares which event types a projector query selects. Without [QueryEventTypes], the projector has no declared event type selection; an empty [QueryEventTypes] attribute allows any event type.")]
    [InlineData("de", "Projector is missing [QueryEventTypes]", "Type 'Sample.CreateCourseProjector' implements Filin.IProjector<TState> but has no [QueryEventTypes]. Add an empty [QueryEventTypes] to allow any event type.", "[QueryEventTypes] declares which event types a projector query selects. Without [QueryEventTypes], the projector has no declared event type selection; an empty [QueryEventTypes] attribute allows any event type.")]
    public async Task Diagnostic_IsLocalizedWithEnglishFallback(
        string cultureName,
        string expectedTitle,
        string expectedMessage,
        string expectedDescription)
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

        var culture = CultureInfo.GetCultureInfo(cultureName);
        var descriptor = DiagnosticDescriptors.MissingProjectorQueryEventTypes;
        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(expectedTitle, descriptor.Title.ToString(culture));
        Assert.Equal(expectedMessage, diagnostics.Single().GetMessage(culture));
        Assert.Equal(expectedDescription, descriptor.Description.ToString(culture));
    }

    [Fact]
    public void DiagnosticDescriptor_HasMetadataAndHelpLink()
    {
        var descriptor = DiagnosticDescriptors.MissingProjectorQueryEventTypes;
        var invariantCulture = CultureInfo.InvariantCulture;

        Assert.Equal(DiagnosticDescriptors.MissingProjectorQueryEventTypesId, descriptor.Id);
        Assert.Equal("Usage", descriptor.Category);
        Assert.Equal(DiagnosticSeverity.Warning, descriptor.DefaultSeverity);
        Assert.Equal("https://github.com/ppetukhov/filin/blob/main/docs/en/analyzer-rules.md#filin404", descriptor.HelpLinkUri);
        Assert.EndsWith(".", descriptor.MessageFormat.ToString(invariantCulture), StringComparison.Ordinal);
        Assert.DoesNotContain("{", descriptor.Title.ToString(invariantCulture), StringComparison.Ordinal);
        Assert.DoesNotContain(".", descriptor.Title.ToString(invariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task CompilationWithoutFilinReferences_ReportsNoDiagnostic()
    {
        var compilation = CSharpCompilation.Create(
            "Test",
            [CSharpSyntaxTree.ParseText("public sealed class Sample;", cancellationToken: TestContext.Current.CancellationToken)],
            [],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var diagnostics = await compilation
            .WithAnalyzers([new MissingProjectorQueryEventTypesAnalyzer()])
            .GetAnalyzerDiagnosticsAsync(TestContext.Current.CancellationToken);

        Assert.Empty(diagnostics);
    }

    static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(string source)
    {
        source = source.Replace("//__PROJECTOR_MEMBERS__", ProjectorMembers, StringComparison.Ordinal);
        var compilation = GeneratorHarness.CreateCompilation(source);

        Assert.Empty(compilation.GetDiagnostics().Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));

        var diagnostics = await compilation
            .WithAnalyzers([new MissingProjectorQueryEventTypesAnalyzer()])
            .GetAnalyzerDiagnosticsAsync();

        return
        [
            .. diagnostics
                .Where(static diagnostic => string.Equals(diagnostic.Id, DiagnosticDescriptors.MissingProjectorQueryEventTypesId, StringComparison.Ordinal))
                .OrderBy(static diagnostic => diagnostic.Location.SourceSpan.Start)
        ];
    }
}
