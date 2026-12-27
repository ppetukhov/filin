using System.Collections.Immutable;
using System.Globalization;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Filin.Generators.Tests;

public sealed class ProjectorAttributeAnalyzerTests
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
    public async Task ClassWithoutAttribute_ReportsDiagnostic()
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
        Assert.Equal(DiagnosticDescriptors.MissingProjectorAttributeId, diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Warning, diagnostic.Severity);
        Assert.Contains("Sample.CreateCourseProjector", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ClassWithAttribute_ReportsNoDiagnostic()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [Projector("CreateCourse")]
            public sealed partial class CreateCourseProjector : IProjector<CourseState>
            {
            //__PROJECTOR_MEMBERS__
            }

            public sealed record CourseState;
            """;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task ClassWithQualifiedAttribute_ReportsNoDiagnostic()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [Filin.Projector("CreateCourse")]
            public sealed partial class CreateCourseProjector : IProjector<CourseState>
            {
            //__PROJECTOR_MEMBERS__
            }

            public sealed record CourseState;
            """;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task StructAndRecordWithoutAttribute_ReportDiagnostics()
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
        Assert.All(diagnostics, diagnostic => Assert.Equal(DiagnosticDescriptors.MissingProjectorAttributeId, diagnostic.Id));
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
    public async Task ForeignProjectorAttribute_DoesNotSuppressDiagnostic()
    {
        const string source = """
            using System;
            using Filin;

            namespace Other
            {
                public sealed class ProjectorAttribute(string name) : Attribute
                {
                    public string Name => name;
                }
            }

            namespace Sample
            {
                [Other.Projector("CreateCourse")]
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

        var diagnostics = await AnalyzeAsync(source);

        Assert.Single(diagnostics);
    }

    [Fact]
    public async Task ClassWithAttributeWithoutInterface_ReportsDiagnosticOnAttribute()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [Projector("CreateCourse")]
            public sealed class NotAProjector;
            """;

        var diagnostics = await AnalyzeAsync(source);

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal(DiagnosticDescriptors.MissingProjectorInterfaceId, diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Warning, diagnostic.Severity);
        Assert.Contains("Sample.NotAProjector", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.Equal(4, diagnostic.Location.GetLineSpan().StartLinePosition.Line);
    }

    [Fact]
    public async Task StructAndRecordWithAttributeWithoutInterface_ReportDiagnostics()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [Projector("Struct")]
            public readonly struct StructProjector;

            [Projector("Record")]
            public sealed record RecordProjector;
            """;

        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(2, diagnostics.Length);
        Assert.All(diagnostics, diagnostic => Assert.Equal(DiagnosticDescriptors.MissingProjectorInterfaceId, diagnostic.Id));
    }

    [Fact]
    public async Task ClassWithAttributeAndDerivedInterface_ReportsNoDiagnostic()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            public interface ICustomProjector : IProjector<CourseState>;

            [Projector("CreateCourse")]
            public sealed class CreateCourseProjector : ICustomProjector
            {
            //__PROJECTOR_MEMBERS__
            }

            public sealed record CourseState;
            """;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Theory]
    [InlineData("ru", "У реализации IProjector нет атрибута обнаружения", "Тип 'Sample.CreateCourseProjector' реализует Filin.IProjector<TState>, но не помечен атрибутом [Projector]. Добавьте [Projector], чтобы генератор кода мог обнаружить проектор.", "Генератор кода обнаруживает обычные проекторы через Filin.ProjectorAttribute, а дескрипторы составных проекторов — через Filin.ChainedProjectorAttribute. Добавьте подходящий атрибут, чтобы реализация получила сгенерированные ProjectorId и метаданные проекции.")]
    [InlineData("en", "IProjector is missing a discovery attribute", "Type 'Sample.CreateCourseProjector' implements Filin.IProjector<TState> but is missing [Projector]. Add [Projector] so the source generator can discover it.", "The source generator discovers regular projectors through Filin.ProjectorAttribute and chained projector descriptors through Filin.ChainedProjectorAttribute. Add the matching attribute so the implementation receives its generated ProjectorId and projection metadata.")]
    [InlineData("de", "IProjector is missing a discovery attribute", "Type 'Sample.CreateCourseProjector' implements Filin.IProjector<TState> but is missing [Projector]. Add [Projector] so the source generator can discover it.", "The source generator discovers regular projectors through Filin.ProjectorAttribute and chained projector descriptors through Filin.ChainedProjectorAttribute. Add the matching attribute so the implementation receives its generated ProjectorId and projection metadata.")]
    public async Task MissingAttributeDiagnostic_IsLocalizedWithEnglishFallback(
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
        var descriptor = DiagnosticDescriptors.MissingProjectorAttribute;
        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(expectedTitle, descriptor.Title.ToString(culture));
        Assert.Equal(expectedMessage, diagnostics.Single().GetMessage(culture));
        Assert.Equal(expectedDescription, descriptor.Description.ToString(culture));
    }

    [Theory]
    [InlineData("ru", "[Projector] или [ChainedProjector] требует соответствующего интерфейса", "Тип 'Sample.NotAProjector' помечен атрибутом [Projector], но не реализует Filin.IProjector<TState>. Реализуйте интерфейс или удалите [Projector].", "Filin.ProjectorAttribute помечает обычный проектор и требует Filin.IProjector<TState>; Filin.ChainedProjectorAttribute помечает дескриптор составного проектора и требует Filin.IChainedProjector<TState>.")]
    [InlineData("en", "[Projector] or [ChainedProjector] requires matching interface", "Type 'Sample.NotAProjector' has [Projector] but does not implement Filin.IProjector<TState>. Implement the interface or remove [Projector].", "Filin.ProjectorAttribute marks a regular projector and requires Filin.IProjector<TState>; Filin.ChainedProjectorAttribute marks a chained projector descriptor and requires Filin.IChainedProjector<TState>.")]
    [InlineData("de", "[Projector] or [ChainedProjector] requires matching interface", "Type 'Sample.NotAProjector' has [Projector] but does not implement Filin.IProjector<TState>. Implement the interface or remove [Projector].", "Filin.ProjectorAttribute marks a regular projector and requires Filin.IProjector<TState>; Filin.ChainedProjectorAttribute marks a chained projector descriptor and requires Filin.IChainedProjector<TState>.")]
    public async Task MissingInterfaceDiagnostic_IsLocalizedWithEnglishFallback(
        string cultureName,
        string expectedTitle,
        string expectedMessage,
        string expectedDescription)
    {
        const string source = """
            using Filin;

            namespace Sample;

            [Projector("CreateCourse")]
            public sealed class NotAProjector;
            """;

        var culture = CultureInfo.GetCultureInfo(cultureName);
        var descriptor = DiagnosticDescriptors.MissingProjectorInterface;
        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(expectedTitle, descriptor.Title.ToString(culture));
        Assert.Equal(expectedMessage, diagnostics.Single().GetMessage(culture));
        Assert.Equal(expectedDescription, descriptor.Description.ToString(culture));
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
            .WithAnalyzers([new ProjectorAttributeAnalyzer()])
            .GetAnalyzerDiagnosticsAsync(TestContext.Current.CancellationToken);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public void DiagnosticDescriptors_HaveMetadataAndHelpLinks()
    {
        var descriptors = new (DiagnosticDescriptor Descriptor, string HelpLinkUri)[]
        {
            (DiagnosticDescriptors.MissingProjectorAttribute, "https://github.com/ppetukhov/filin/blob/main/docs/en/analyzer-rules.md#filin203"),
            (DiagnosticDescriptors.MissingProjectorInterface, "https://github.com/ppetukhov/filin/blob/main/docs/en/analyzer-rules.md#filin204")
        };
        var invariantCulture = CultureInfo.InvariantCulture;

        Assert.Equal(
            [DiagnosticDescriptors.MissingProjectorAttributeId, DiagnosticDescriptors.MissingProjectorInterfaceId],
            descriptors.Select(static item => item.Descriptor.Id).ToArray());

        foreach (var (descriptor, helpLinkUri) in descriptors)
        {
            Assert.Equal("Usage", descriptor.Category);
            Assert.Equal(DiagnosticSeverity.Warning, descriptor.DefaultSeverity);
            Assert.False(string.IsNullOrWhiteSpace(descriptor.Description.ToString(invariantCulture)));
            Assert.Equal(helpLinkUri, descriptor.HelpLinkUri);

            var title = descriptor.Title.ToString(invariantCulture);
            Assert.False(string.IsNullOrWhiteSpace(title));
            Assert.DoesNotContain("{", title, StringComparison.Ordinal);
            Assert.DoesNotContain(".", title, StringComparison.Ordinal);
            Assert.EndsWith(".", descriptor.MessageFormat.ToString(invariantCulture), StringComparison.Ordinal);
        }
    }

    static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(string source)
    {
        source = source.Replace("//__PROJECTOR_MEMBERS__", ProjectorMembers, StringComparison.Ordinal);
        var compilation = GeneratorHarness.CreateCompilation(source);

        Assert.Empty(compilation.GetDiagnostics().Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));

        var diagnostics = await compilation
            .WithAnalyzers([new ProjectorAttributeAnalyzer()])
            .GetAnalyzerDiagnosticsAsync();

        return
        [
            .. diagnostics.Where(static diagnostic =>
                diagnostic.Id is DiagnosticDescriptors.MissingProjectorAttributeId or DiagnosticDescriptors.MissingProjectorInterfaceId)
        ];
    }
}
