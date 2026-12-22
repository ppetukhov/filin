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

    [Theory]
    [InlineData("ru", "Тип, реализующий IDecider, должен быть помечен атрибутом [Decider]", "Тип 'Sample.CreateCourseDecider' реализует Filin.IDecider<TCommand, TState>, но не помечен атрибутом [Decider]. Добавьте атрибут, чтобы генератор кода мог обнаружить этот тип.")]
    [InlineData("en", "Type implementing IDecider must be marked with [Decider]", "Type 'Sample.CreateCourseDecider' implements Filin.IDecider<TCommand, TState> but is not marked with [Decider]. Add the attribute so the source generator can discover it.")]
    [InlineData("de", "Type implementing IDecider must be marked with [Decider]", "Type 'Sample.CreateCourseDecider' implements Filin.IDecider<TCommand, TState> but is not marked with [Decider]. Add the attribute so the source generator can discover it.")]
    public async Task Diagnostic_IsLocalizedWithEnglishFallback(string cultureName, string expectedTitle, string expectedMessage)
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
    }

    [Fact]
    public void MissingPartialDiagnostic_IsLocalized()
    {
        var descriptor = DiagnosticDescriptors.MissingPartialForGetTags;
        var culture = CultureInfo.GetCultureInfo("ru");

        Assert.Equal("Тип, реализующий IWithQueryTags, должен быть partial", descriptor.Title.ToString(culture));
        Assert.Equal(
            "Тип 'Sample.CreateCourse' реализует IWithQueryTags и не имеет реализации GetTags(). Отметьте его как partial, чтобы генератор мог создать метод GetTags().",
            string.Format(culture, descriptor.MessageFormat.ToString(culture) ?? string.Empty, "Sample.CreateCourse"));
    }

    static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(string source)
    {
        var compilation = GeneratorHarness.CreateCompilation(source);

        Assert.Empty(compilation.GetDiagnostics().Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));

        var diagnostics = await compilation
            .WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(new DeciderAttributeAnalyzer()))
            .GetAnalyzerDiagnosticsAsync();

        return [.. diagnostics.Where(static diagnostic => diagnostic.Id == DiagnosticDescriptors.MissingDeciderAttributeId)];
    }
}
