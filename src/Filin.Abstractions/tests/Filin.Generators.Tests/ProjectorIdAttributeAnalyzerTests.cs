using System.Collections.Immutable;
using System.Globalization;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Filin.Generators.Tests;

public sealed class ProjectorIdAttributeAnalyzerTests
{
    const string ProjectorMembers = """
        public static ProjectorId ProjectorId => new("CreateCourse");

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
        Assert.Equal(DiagnosticDescriptors.MissingProjectorIdAttributeId, diagnostic.Id);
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

            [ProjectorId("CreateCourse")]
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

            [Filin.ProjectorId("CreateCourse")]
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
        Assert.All(diagnostics, diagnostic => Assert.Equal(DiagnosticDescriptors.MissingProjectorIdAttributeId, diagnostic.Id));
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
    public async Task ForeignProjectorIdAttribute_DoesNotSuppressDiagnostic()
    {
        const string source = """
            using System;
            using Filin;

            namespace Other
            {
                public sealed class ProjectorIdAttribute(string name) : Attribute
                {
                    public string Name => name;
                }
            }

            namespace Sample
            {
                [Other.ProjectorId("CreateCourse")]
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

            [ProjectorId("CreateCourse")]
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

            [ProjectorId("Struct")]
            public readonly struct StructProjector;

            [ProjectorId("Record")]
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

            [ProjectorId("CreateCourse")]
            public sealed class CreateCourseProjector : ICustomProjector
            {
            //__PROJECTOR_MEMBERS__
            }

            public sealed record CourseState;
            """;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Theory]
    [InlineData("ru", "Реализация IProjector требует [ProjectorId]", "Тип 'Sample.CreateCourseProjector' реализует Filin.IProjector<TState>, но не помечен атрибутом [ProjectorId]. Добавьте атрибут, чтобы генератор кода мог обнаружить этот тип.", "Генератор кода обнаруживает проекторы через Filin.ProjectorIdAttribute; добавьте атрибут, чтобы реализация получила сгенерированное свойство ProjectorId.")]
    [InlineData("en", "IProjector implementations require [ProjectorId]", "Type 'Sample.CreateCourseProjector' implements Filin.IProjector<TState> but is not marked with [ProjectorId]. Add the attribute so the source generator can discover it.", "The source generator discovers projectors through Filin.ProjectorIdAttribute; add the attribute so the implementation receives its generated ProjectorId.")]
    [InlineData("de", "IProjector implementations require [ProjectorId]", "Type 'Sample.CreateCourseProjector' implements Filin.IProjector<TState> but is not marked with [ProjectorId]. Add the attribute so the source generator can discover it.", "The source generator discovers projectors through Filin.ProjectorIdAttribute; add the attribute so the implementation receives its generated ProjectorId.")]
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
        var descriptor = DiagnosticDescriptors.MissingProjectorIdAttribute;
        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(expectedTitle, descriptor.Title.ToString(culture));
        Assert.Equal(expectedMessage, diagnostics.Single().GetMessage(culture));
        Assert.Equal(expectedDescription, descriptor.Description.ToString(culture));
    }

    [Theory]
    [InlineData("ru", "[ProjectorId] требует реализации IProjector", "Тип 'Sample.NotAProjector' помечен атрибутом [ProjectorId], но не реализует Filin.IProjector<TState>. Реализуйте интерфейс или удалите атрибут.", "Filin.ProjectorIdAttribute помечает тип как проектор; такой тип должен реализовывать Filin.IProjector<TState>.")]
    [InlineData("en", "[ProjectorId] requires IProjector implementation", "Type 'Sample.NotAProjector' is marked with [ProjectorId] but does not implement Filin.IProjector<TState>. Implement the interface or remove the attribute.", "Filin.ProjectorIdAttribute marks a type as a projector; the annotated type must implement Filin.IProjector<TState>.")]
    [InlineData("de", "[ProjectorId] requires IProjector implementation", "Type 'Sample.NotAProjector' is marked with [ProjectorId] but does not implement Filin.IProjector<TState>. Implement the interface or remove the attribute.", "Filin.ProjectorIdAttribute marks a type as a projector; the annotated type must implement Filin.IProjector<TState>.")]
    public async Task MissingInterfaceDiagnostic_IsLocalizedWithEnglishFallback(
        string cultureName,
        string expectedTitle,
        string expectedMessage,
        string expectedDescription)
    {
        const string source = """
            using Filin;

            namespace Sample;

            [ProjectorId("CreateCourse")]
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
            .WithAnalyzers([new ProjectorIdAttributeAnalyzer()])
            .GetAnalyzerDiagnosticsAsync(TestContext.Current.CancellationToken);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public void DiagnosticDescriptors_HaveMetadataAndHelpLinks()
    {
        var descriptors = new (DiagnosticDescriptor Descriptor, string HelpLinkUri)[]
        {
            (DiagnosticDescriptors.MissingProjectorIdAttribute, "https://github.com/ppetukhov/filin/blob/main/docs/en/analyzer-rules.md#filin004"),
            (DiagnosticDescriptors.MissingProjectorInterface, "https://github.com/ppetukhov/filin/blob/main/docs/en/analyzer-rules.md#filin005")
        };
        var invariantCulture = CultureInfo.InvariantCulture;

        Assert.Equal(
            [DiagnosticDescriptors.MissingProjectorIdAttributeId, DiagnosticDescriptors.MissingProjectorInterfaceId],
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
            .WithAnalyzers([new ProjectorIdAttributeAnalyzer()])
            .GetAnalyzerDiagnosticsAsync();

        return
        [
            .. diagnostics.Where(static diagnostic =>
                diagnostic.Id is DiagnosticDescriptors.MissingProjectorIdAttributeId or DiagnosticDescriptors.MissingProjectorInterfaceId)
        ];
    }
}
