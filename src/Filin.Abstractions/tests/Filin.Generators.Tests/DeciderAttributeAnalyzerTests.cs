using System.Collections.Immutable;
using System.Globalization;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Filin.Generators.Tests;

public sealed class DeciderAttributeAnalyzerTests
{
    const string DomainTypes = """
        public sealed class CreateCourse : ICommand<ActiveCourses>
        {
            public Tags GetTags() => [];
        }

        public sealed class ActiveCourses;
        """;

    [Fact]
    public async Task ClassWithoutAttribute_ReportsDiagnostic()
    {
        const string source = """
            using Filin;

            namespace Sample;

            public sealed class CreateCourseDecider : IDecider<CreateCourse, ActiveCourses>
            {
                public static DecideResult Decide(CreateCourse command) => throw new NotImplementedException();
                public static DecideResult Decide(CreateCourse command, ActiveCourses state) => throw new NotImplementedException();
            }

            """ + DomainTypes;

        var diagnostics = await AnalyzeAsync(source);

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal(DiagnosticDescriptors.MissingDeciderAttributeId, diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Warning, diagnostic.Severity);
        Assert.Contains("Sample.CreateCourseDecider", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ClassWithAttribute_ReportsNoDiagnostic()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [Decider]
            public sealed class CreateCourseDecider : IDecider<CreateCourse, ActiveCourses>
            {
                public static DecideResult Decide(CreateCourse command) => throw new NotImplementedException();
                public static DecideResult Decide(CreateCourse command, ActiveCourses state) => throw new NotImplementedException();
            }

            """ + DomainTypes;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task ClassWithQualifiedAttribute_ReportsNoDiagnostic()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [Filin.Decider]
            public sealed class CreateCourseDecider : IDecider<CreateCourse, ActiveCourses>
            {
                public static DecideResult Decide(CreateCourse command) => throw new NotImplementedException();
                public static DecideResult Decide(CreateCourse command, ActiveCourses state) => throw new NotImplementedException();
            }

            """ + DomainTypes;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task StructAndRecordWithoutAttribute_ReportDiagnostics()
    {
        const string source = """
            using Filin;

            namespace Sample;

            public readonly struct StructDecider : IDecider<CreateCourse, ActiveCourses>
            {
                public static DecideResult Decide(CreateCourse command) => throw new NotImplementedException();
                public static DecideResult Decide(CreateCourse command, ActiveCourses state) => throw new NotImplementedException();
            }

            public sealed record RecordDecider : IDecider<CreateCourse, ActiveCourses>
            {
                public static DecideResult Decide(CreateCourse command) => throw new NotImplementedException();
                public static DecideResult Decide(CreateCourse command, ActiveCourses state) => throw new NotImplementedException();
            }

            """ + DomainTypes;

        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(2, diagnostics.Length);
        Assert.All(diagnostics, diagnostic => Assert.Equal(DiagnosticDescriptors.MissingDeciderAttributeId, diagnostic.Id));
    }

    [Fact]
    public async Task InterfaceDerivedFromIDecider_ReportsNoDiagnostic()
    {
        const string source = """
            using Filin;

            namespace Sample;

            public interface ICustomDecider : IDecider<CreateCourse, ActiveCourses>;

            """ + DomainTypes;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Fact]
    public async Task ClassImplementingDerivedInterface_ReportsDiagnostic()
    {
        const string source = """
            using Filin;

            namespace Sample;

            public interface ICustomDecider : IDecider<CreateCourse, ActiveCourses>;

            public sealed class CreateCourseDecider : ICustomDecider
            {
                public static DecideResult Decide(CreateCourse command) => throw new NotImplementedException();
                public static DecideResult Decide(CreateCourse command, ActiveCourses state) => throw new NotImplementedException();
            }

            """ + DomainTypes;

        var diagnostics = await AnalyzeAsync(source);

        Assert.Single(diagnostics);
    }

    [Fact]
    public async Task ForeignDeciderAttribute_DoesNotSuppressDiagnostic()
    {
        const string source = """
            using Filin;

            namespace Other
            {
                public sealed class DeciderAttribute : Attribute;
            }

            namespace Sample
            {
                [Other.Decider]
                public sealed class CreateCourseDecider : IDecider<CreateCourse, ActiveCourses>
                {
                    public static DecideResult Decide(CreateCourse command) => throw new NotImplementedException();
                    public static DecideResult Decide(CreateCourse command, ActiveCourses state) => throw new NotImplementedException();
                }

                public sealed class CreateCourse : ICommand<ActiveCourses>
                {
                    public Tags GetTags() => [];
                }

                public sealed class ActiveCourses;
            }
            """;

        var diagnostics = await AnalyzeAsync(source);

        Assert.Single(diagnostics);
    }

    [Fact]
    public async Task PartialClassWithoutAttribute_ReportsSingleDiagnostic()
    {
        const string source = """
            using Filin;

            namespace Sample;

            public sealed partial class CreateCourseDecider : IDecider<CreateCourse, ActiveCourses>
            {
                public static DecideResult Decide(CreateCourse command) => throw new NotImplementedException();
            }

            public sealed partial class CreateCourseDecider
            {
                public static DecideResult Decide(CreateCourse command, ActiveCourses state) => throw new NotImplementedException();
            }

            """ + DomainTypes;

        var diagnostics = await AnalyzeAsync(source);

        Assert.Single(diagnostics);
    }

    [Fact]
    public async Task ClassWithAttributeWithoutInterface_ReportsDiagnosticOnAttribute()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [Decider]
            public sealed class NotADecider;
            """;

        var diagnostics = await AnalyzeAsync(source);

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal(DiagnosticDescriptors.MissingDeciderInterfaceId, diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Warning, diagnostic.Severity);
        Assert.Contains("Sample.NotADecider", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.Equal(4, diagnostic.Location.GetLineSpan().StartLinePosition.Line);
    }

    [Fact]
    public async Task StructAndRecordWithAttributeWithoutInterface_ReportDiagnostics()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [Decider]
            public readonly struct StructDecider;

            [Decider]
            public sealed record RecordDecider;
            """;

        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(2, diagnostics.Length);
        Assert.All(diagnostics, diagnostic => Assert.Equal(DiagnosticDescriptors.MissingDeciderInterfaceId, diagnostic.Id));
    }

    [Fact]
    public async Task ClassWithAttributeAndDerivedInterface_ReportsNoDiagnostic()
    {
        const string source = """
            using Filin;

            namespace Sample;

            public interface ICustomDecider : IDecider<CreateCourse, ActiveCourses>;

            [Decider]
            public sealed class CreateCourseDecider : ICustomDecider
            {
                public static DecideResult Decide(CreateCourse command) => throw new NotImplementedException();
                public static DecideResult Decide(CreateCourse command, ActiveCourses state) => throw new NotImplementedException();
            }

            """ + DomainTypes;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Theory]
    [InlineData("ru", "[Decider] требует реализации IDecider", "Тип 'Sample.NotADecider' помечен атрибутом [Decider], но не реализует Filin.IDecider<TCommand, TState>. Реализуйте интерфейс или удалите атрибут.", "Filin.DeciderAttribute помечает тип как decider; такой тип должен реализовывать Filin.IDecider<TCommand, TState>.")]
    [InlineData("en", "[Decider] requires IDecider implementation", "Type 'Sample.NotADecider' is marked with [Decider] but does not implement Filin.IDecider<TCommand, TState>. Implement the interface or remove the attribute.", "Filin.DeciderAttribute marks a type as a decider; the annotated type must implement Filin.IDecider<TCommand, TState>.")]
    [InlineData("de", "[Decider] requires IDecider implementation", "Type 'Sample.NotADecider' is marked with [Decider] but does not implement Filin.IDecider<TCommand, TState>. Implement the interface or remove the attribute.", "Filin.DeciderAttribute marks a type as a decider; the annotated type must implement Filin.IDecider<TCommand, TState>.")]
    public async Task MissingInterfaceDiagnostic_IsLocalizedWithEnglishFallback(
        string cultureName,
        string expectedTitle,
        string expectedMessage,
        string expectedDescription)
    {
        const string source = """
            using Filin;

            namespace Sample;

            [Decider]
            public sealed class NotADecider;
            """;

        var culture = CultureInfo.GetCultureInfo(cultureName);
        var descriptor = DiagnosticDescriptors.MissingDeciderInterface;
        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(expectedTitle, descriptor.Title.ToString(culture));
        Assert.Equal(expectedMessage, diagnostics.Single().GetMessage(culture));
        Assert.Equal(expectedDescription, descriptor.Description.ToString(culture));
    }

    [Theory]
    [InlineData("ru", "Реализация IDecider требует [Decider]", "Тип 'Sample.CreateCourseDecider' реализует Filin.IDecider<TCommand, TState>, но не помечен атрибутом [Decider]. Добавьте атрибут, чтобы генератор кода мог обнаружить этот тип.", "Генератор кода обнаруживает decider-типы только через Filin.DeciderAttribute; добавьте атрибут, чтобы реализация попала в сгенерированный манифест decider-типов.")]
    [InlineData("en", "IDecider implementations require [Decider]", "Type 'Sample.CreateCourseDecider' implements Filin.IDecider<TCommand, TState> but is not marked with [Decider]. Add the attribute so the source generator can discover it.", "The source generator discovers deciders only through Filin.DeciderAttribute; add the attribute so the implementation is included in the generated decider manifest.")]
    [InlineData("de", "IDecider implementations require [Decider]", "Type 'Sample.CreateCourseDecider' implements Filin.IDecider<TCommand, TState> but is not marked with [Decider]. Add the attribute so the source generator can discover it.", "The source generator discovers deciders only through Filin.DeciderAttribute; add the attribute so the implementation is included in the generated decider manifest.")]
    public async Task Diagnostic_IsLocalizedWithEnglishFallback(
        string cultureName,
        string expectedTitle,
        string expectedMessage,
        string expectedDescription)
    {
        const string source = """
            using Filin;

            namespace Sample;

            public sealed class CreateCourseDecider : IDecider<CreateCourse, ActiveCourses>
            {
                public static DecideResult Decide(CreateCourse command) => throw new NotImplementedException();
                public static DecideResult Decide(CreateCourse command, ActiveCourses state) => throw new NotImplementedException();
            }

            """ + DomainTypes;

        var culture = CultureInfo.GetCultureInfo(cultureName);
        var descriptor = DiagnosticDescriptors.MissingDeciderAttribute;
        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(expectedTitle, descriptor.Title.ToString(culture));
        Assert.Equal(expectedMessage, diagnostics.Single().GetMessage(culture));
        Assert.Equal(expectedDescription, descriptor.Description.ToString(culture));
    }

    [Fact]
    public void MissingPartialDiagnostic_IsLocalized()
    {
        var descriptor = DiagnosticDescriptors.MissingPartialModifier;
        var culture = CultureInfo.GetCultureInfo("ru");

        Assert.Equal("Типы с генерируемыми членами должны быть partial", descriptor.Title.ToString(culture));
        Assert.Equal(
            "Тип 'Sample.CreateCourse' или один из объемлющих его типов не объявлен partial, поэтому генератор не может добавить члены, требуемые для IWithQueryTags. Отметьте тип и объемлющие его типы как partial.",
            string.Format(culture, descriptor.MessageFormat.ToString(culture) ?? string.Empty, "Sample.CreateCourse", "IWithQueryTags"));
        Assert.Equal(
            "Генератор кода добавляет члены типам, реализующим IWithQueryTags, и типам с атрибутами проекторов и запросов Filin. Отметьте такие типы и объемлющие их типы как partial, чтобы генератор мог добавить эти члены.",
            descriptor.Description.ToString(culture));
    }

    [Fact]
    public void DiagnosticDescriptors_HaveMetadataAndHelpLinks()
    {
        var descriptors = new (DiagnosticDescriptor Descriptor, string HelpLinkUri)[]
        {
            (DiagnosticDescriptors.MissingPartialModifier, "https://github.com/ppetukhov/filin/blob/main/docs/en/analyzer-rules.md#filin001"),
            (DiagnosticDescriptors.MissingDeciderAttribute, "https://github.com/ppetukhov/filin/blob/main/docs/en/analyzer-rules.md#filin002"),
            (DiagnosticDescriptors.MissingDeciderInterface, "https://github.com/ppetukhov/filin/blob/main/docs/en/analyzer-rules.md#filin003")
        };
        var invariantCulture = CultureInfo.InvariantCulture;

        Assert.Equal(
            [DiagnosticDescriptors.MissingPartialModifierId, DiagnosticDescriptors.MissingDeciderAttributeId, DiagnosticDescriptors.MissingDeciderInterfaceId],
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
        var compilation = GeneratorHarness.CreateCompilation(source);

        Assert.Empty(compilation.GetDiagnostics().Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));

        var diagnostics = await compilation
            .WithAnalyzers([new DeciderAttributeAnalyzer()])
            .GetAnalyzerDiagnosticsAsync();

        return
        [
            .. diagnostics.Where(static diagnostic =>
                diagnostic.Id is DiagnosticDescriptors.MissingDeciderAttributeId or DiagnosticDescriptors.MissingDeciderInterfaceId)
        ];
    }
}
