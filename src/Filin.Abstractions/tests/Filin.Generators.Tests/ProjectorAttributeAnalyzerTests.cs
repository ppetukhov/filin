using System.Collections.Immutable;
using System.Globalization;
using System.Reflection;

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
    public async Task MinimalIProjectorOnlyCompilation_ReportsMissingAttribute()
    {
        const string source = """
            namespace Filin
            {
                public interface IProjector<TState>
                    where TState : notnull
                {
                }
            }

            namespace Sample
            {
                public sealed record CourseState;

                public sealed class CreateCourseProjector : Filin.IProjector<CourseState>;
            }
            """;
        var compilation = CreateCompilationWithoutFilinAbstractions(source);

        Assert.Empty(compilation.GetDiagnostics(TestContext.Current.CancellationToken).Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));

        var diagnostics = await compilation
            .WithAnalyzers([new ProjectorAttributeAnalyzer()])
            .GetAnalyzerDiagnosticsAsync(TestContext.Current.CancellationToken);

        var diagnostic = Assert.Single(diagnostics, static item =>
            item.Id is DiagnosticDescriptors.MissingProjectorAttributeId or DiagnosticDescriptors.MissingProjectorInterfaceId);
        Assert.Equal(DiagnosticDescriptors.MissingProjectorAttributeId, diagnostic.Id);
        Assert.Contains("IProjector<TState>", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task MinimalIChainedProjectorOnlyCompilation_ReportsMissingAttribute()
    {
        const string source = """
            namespace Filin
            {
                public interface IChainedProjector<TState>
                    where TState : notnull
                {
                }
            }

            namespace Sample
            {
                public sealed record LoanState;

                public sealed class LoanStateProjector : Filin.IChainedProjector<LoanState>;
            }
            """;
        var compilation = CreateCompilationWithoutFilinAbstractions(source);

        Assert.Empty(compilation.GetDiagnostics(TestContext.Current.CancellationToken).Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));

        var diagnostics = await compilation
            .WithAnalyzers([new ProjectorAttributeAnalyzer()])
            .GetAnalyzerDiagnosticsAsync(TestContext.Current.CancellationToken);

        var diagnostic = Assert.Single(diagnostics, static item =>
            item.Id is DiagnosticDescriptors.MissingProjectorAttributeId or DiagnosticDescriptors.MissingProjectorInterfaceId);
        Assert.Equal(DiagnosticDescriptors.MissingProjectorAttributeId, diagnostic.Id);
        Assert.Contains("IChainedProjector<TState>", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public void ImplementsInterface_MatchesInterfaceItself()
    {
        var compilation = GeneratorHarness.CreateCompilation("public sealed class Sample;");
        var projectorType = compilation.GetTypeByMetadataName("Filin.IProjector`1")
            ?? throw new InvalidOperationException("IProjector was not found.");
        var method = typeof(ProjectorAttributeAnalyzer).GetMethod(
            "ImplementsInterface",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
            ?? throw new InvalidOperationException("Method 'ImplementsInterface' was not found.");

        var result = (bool)method.Invoke(null, [projectorType, projectorType])!;

        Assert.True(result);
    }

    [Fact]
    public async Task MetadataProjectorsWithAndWithoutAttributes_DoNotReportDiagnostics()
    {
        const string externalSource = """
            using Filin;

            namespace External;

            public sealed record CourseState;

            [Projector("AttributeOnly")]
            public sealed class AttributeOnly;

            [ChainedProjector("ChainedAttributeOnly")]
            public sealed class ChainedAttributeOnly;

            public sealed class MissingAttributeProjector : IProjector<CourseState>
            {
                public static ProjectorId ProjectorId => new("MissingAttribute");
                public static bool InMemoryOnly => false;
                public static ProjectionId GetProjectionId(Tags tags) => throw new NotImplementedException();
                public static DcbQuery GetQuery(Tags tags) => throw new NotImplementedException();
                public static CourseState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
                public static CourseState Project(DcbEventSequenced domainEvent, CourseState state) => throw new NotImplementedException();
            }
            """;
        var externalCompilation = GeneratorHarness.CreateCompilation(externalSource, assemblyName: "ExternalProjectors");
        using var stream = new MemoryStream();
        var emitResult = externalCompilation.Emit(stream, cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(emitResult.Success, string.Join(Environment.NewLine, emitResult.Diagnostics));

        var reference = MetadataReference.CreateFromImage(stream.ToArray());
        var consumerCompilation = CSharpCompilation.Create(
            "Consumer",
            [CSharpSyntaxTree.ParseText(
                "namespace Consumer; public sealed class Placeholder;",
                new CSharpParseOptions(LanguageVersion.Preview),
                cancellationToken: TestContext.Current.CancellationToken)],
            [.. GeneratorHarness.MetadataReferences, reference],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

        var diagnostics = await consumerCompilation
            .WithAnalyzers([new ProjectorAttributeAnalyzer()])
            .GetAnalyzerDiagnosticsAsync(TestContext.Current.CancellationToken);

        Assert.Empty(diagnostics.Where(static diagnostic =>
            diagnostic.Id is DiagnosticDescriptors.MissingProjectorAttributeId or DiagnosticDescriptors.MissingProjectorInterfaceId));

        var projectorType = GetType(consumerCompilation, "Filin.IProjector`1");
        var chainedProjectorType = GetType(consumerCompilation, "Filin.IChainedProjector`1");
        var projectorAttribute = GetType(consumerCompilation, "Filin.ProjectorAttribute");
        var chainedProjectorAttribute = GetType(consumerCompilation, "Filin.ChainedProjectorAttribute");
        var analyzeSymbol = typeof(ProjectorAttributeAnalyzer).GetMethod(
            "AnalyzeSymbol",
            BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException("Method 'AnalyzeSymbol' was not found.");
        var reportMissingAttribute = typeof(ProjectorAttributeAnalyzer).GetMethod(
            "ReportMissingAttribute",
            BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException("Method 'ReportMissingAttribute' was not found.");

        foreach (var typeName in new[] { "External.AttributeOnly", "External.ChainedAttributeOnly" })
        {
            var metadataType = GetType(consumerCompilation, typeName);
            var context = CreateSymbolAnalysisContext(consumerCompilation, metadataType);
            analyzeSymbol.Invoke(null, [context, projectorType, chainedProjectorType, projectorAttribute, chainedProjectorAttribute]);
        }

        var missingAttributeType = GetType(consumerCompilation, "External.MissingAttributeProjector");
        var missingContext = CreateSymbolAnalysisContext(consumerCompilation, missingAttributeType);
        reportMissingAttribute.Invoke(
            null,
            [missingContext, missingAttributeType, "Filin.IProjector<TState>", "[Projector]"]);
    }

    static INamedTypeSymbol GetType(Compilation compilation, string metadataName) =>
        compilation.GetTypeByMetadataName(metadataName)
        ?? throw new InvalidOperationException($"Type '{metadataName}' was not found.");

    static SymbolAnalysisContext CreateSymbolAnalysisContext(Compilation compilation, ISymbol symbol)
    {
        var constructor = typeof(SymbolAnalysisContext)
            .GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .Single(candidate =>
            {
                var parameterTypes = candidate.GetParameters().Select(static parameter => parameter.ParameterType).ToArray();

                return parameterTypes.Length == 6 &&
                    parameterTypes[0] == typeof(ISymbol) &&
                    parameterTypes[1] == typeof(Compilation) &&
                    parameterTypes[2] == typeof(AnalyzerOptions) &&
                    parameterTypes[3] == typeof(Action<Diagnostic>) &&
                    parameterTypes[4] == typeof(Func<Diagnostic, bool>) &&
                    parameterTypes[5] == typeof(CancellationToken);
            });
        var arguments = new object?[]
        {
            symbol,
            compilation,
            new AnalyzerOptions([]),
            new Action<Diagnostic>(static _ => throw new InvalidOperationException("Unexpected diagnostic.")),
            new Func<Diagnostic, bool>(static _ => true),
            TestContext.Current.CancellationToken
        };

        return (SymbolAnalysisContext)constructor.Invoke(arguments);
    }

    static CSharpCompilation CreateCompilationWithoutFilinAbstractions(string source)
    {
        var references = GeneratorHarness.MetadataReferences
            .Where(static reference =>
                reference is not PortableExecutableReference { FilePath: string path } ||
                !string.Equals(Path.GetFileName(path), "Filin.Abstractions.dll", StringComparison.OrdinalIgnoreCase))
            .ToImmutableArray();

        return CSharpCompilation.Create(
            "TestProject",
            [CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Preview))],
            references,
            new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable));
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
