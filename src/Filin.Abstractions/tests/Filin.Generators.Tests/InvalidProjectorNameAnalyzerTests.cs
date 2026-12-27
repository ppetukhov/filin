using System.Collections.Immutable;
using System.Globalization;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Filin.Generators.Tests;

public sealed class InvalidProjectorNameAnalyzerTests
{
    [Fact]
    public async Task InvalidProjectorNames_ReportDiagnostics()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [Projector("")]
            public sealed class EmptyProjector;

            [Projector("   ")]
            public sealed class WhitespaceOnlyProjector;

            [Projector(" Leading")]
            public sealed class LeadingWhitespaceProjector;

            [Projector("Trailing ")]
            public sealed class TrailingWhitespaceProjector;

            [Projector("Internal Name")]
            public sealed class InternalWhitespaceProjector;

            [Projector("Internal\tName", 1)]
            public sealed class InternalTabProjector;

            [Projector("Invalid\u200BName")]
            public sealed class FormatCharacterProjector;

            [Projector("Invalid\u2028Name")]
            public sealed class LineSeparatorProjector;

            [Projector("Versioned@1")]
            public sealed class VersionSuffixWithoutVersionProjector;

            [Projector("Versioned@1", 0)]
            public sealed class VersionedWithZeroVersionProjector;

            [Projector("Versioned@1", version: 1)]
            public sealed class VersionedWithNamedVersionProjector;

            [Projector(version: 1, name: "Invalid\tName")]
            public sealed class InvalidNamedArgumentsProjector;

            [Projector("At@Allowed")]
            public sealed class AtCharacterProjector;

            [Projector("Valid")]
            public sealed class ValidProjector;
            """;

        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(9, diagnostics.Length);
        Assert.All(diagnostics, static diagnostic =>
            Assert.Equal(DiagnosticDescriptors.InvalidProjectorNameId, diagnostic.Id));
    }

    [Fact]
    public async Task InvalidChainedProjectorName_ReportsDiagnostic()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [ChainedProjector("Invalid\tName")]
            public sealed class InvalidChainedProjector;
            """;

        var diagnostics = await AnalyzeAsync(source);

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal(DiagnosticDescriptors.InvalidProjectorNameId, diagnostic.Id);
        Assert.Contains("Invalid\tName", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ConstantAndNullProjectorNames_AreValidated()
    {
        const string source = """
            using Filin;

            namespace Sample;

            public static class Names
            {
                public const string Invalid = "Bad\tName";
            }

            [Projector(Names.Invalid)]
            public sealed class ConstantProjector;

            [Projector(null)]
            public sealed class NullProjector;
            """;

        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(2, diagnostics.Length);
        Assert.All(diagnostics, static diagnostic =>
            Assert.Equal(DiagnosticDescriptors.InvalidProjectorNameId, diagnostic.Id));
    }

    [Fact]
    public async Task ForeignProjectorAttributeWithSameName_IsIgnored()
    {
        const string source = """
            using System;

            namespace Other
            {
                [AttributeUsage(AttributeTargets.Class)]
                public sealed class ProjectorAttribute(string name) : Attribute;
            }

            namespace Sample
            {
                [Other.Projector("Bad\tName")]
                public sealed class NotAProjector;
            }
            """;

        Assert.Empty(await AnalyzeAsync(source));
    }

    [Theory]
    [InlineData("ru", "Некорректное имя проектора", "Имя проектора 'Bad@1' некорректно. Имя должно быть непустым, не начинаться и не заканчиваться пробельным символом, содержать хотя бы один непробельный символ и не содержать управляющие или невидимые форматирующие символы и разделители строк и абзацев; видимые пробелы допустимы только внутри имени; имя, оканчивающееся на '@<цифры>', требует аргумента версии.", "Filin использует имена [Projector] и [ChainedProjector] как канонические идентификаторы проекторов. Имена могут содержать видимые пробельные символы Unicode категории Zs и '@' только внутри имени: они должны содержать хотя бы один непробельный символ, не начинаться и не заканчиваться пробельным символом и не могут содержать управляющие символы, форматирующие символы Unicode и разделители строк и абзацев. Имя, оканчивающееся на '@' с последующими цифрами, неоднозначно с формой Name@Version, поэтому версию нужно указывать аргументом атрибута.")]
    [InlineData("en", "Invalid projector name", "Projector name 'Bad@1' is invalid. Names must be non-empty, must not start or end with whitespace, contain a non-whitespace character, and must not contain control or invisible formatting characters or line/paragraph separators; printable spaces are allowed only inside a name; a name ending with '@<digits>' requires a version argument.", "Filin uses [Projector] and [ChainedProjector] names as canonical projector identifiers. Names may contain printable Unicode space separators (category Zs) and '@' only inside the name: they must contain at least one non-whitespace character, must not start or end with whitespace, and cannot contain control characters, Unicode formatting characters, or line and paragraph separators. A name ending with '@' followed by digits is ambiguous with the Name@Version form and requires the version to be supplied as the attribute argument.")]
    [InlineData("de", "Invalid projector name", "Projector name 'Bad@1' is invalid. Names must be non-empty, must not start or end with whitespace, contain a non-whitespace character, and must not contain control or invisible formatting characters or line/paragraph separators; printable spaces are allowed only inside a name; a name ending with '@<digits>' requires a version argument.", "Filin uses [Projector] and [ChainedProjector] names as canonical projector identifiers. Names may contain printable Unicode space separators (category Zs) and '@' only inside the name: they must contain at least one non-whitespace character, must not start or end with whitespace, and cannot contain control characters, Unicode formatting characters, or line and paragraph separators. A name ending with '@' followed by digits is ambiguous with the Name@Version form and requires the version to be supplied as the attribute argument.")]
    public async Task Diagnostic_IsLocalizedWithEnglishFallback(
        string cultureName,
        string expectedTitle,
        string expectedMessage,
        string expectedDescription)
    {
        const string source = """
            using Filin;

            namespace Sample;

            [Projector("Bad@1")]
            public sealed class InvalidProjector;
            """;

        var culture = CultureInfo.GetCultureInfo(cultureName);
        var descriptor = DiagnosticDescriptors.InvalidProjectorName;
        var diagnostics = await AnalyzeAsync(source);

        Assert.Equal(expectedTitle, descriptor.Title.ToString(culture));
        Assert.Equal(expectedMessage, diagnostics.Single().GetMessage(culture));
        Assert.Equal(expectedDescription, descriptor.Description.ToString(culture));
    }

    [Fact]
    public void DiagnosticDescriptor_HasMetadataAndHelpLink()
    {
        var descriptor = DiagnosticDescriptors.InvalidProjectorName;
        var invariantCulture = CultureInfo.InvariantCulture;

        Assert.Equal(DiagnosticDescriptors.InvalidProjectorNameId, descriptor.Id);
        Assert.Equal("Naming", descriptor.Category);
        Assert.Equal(DiagnosticSeverity.Warning, descriptor.DefaultSeverity);
        Assert.Equal("https://github.com/ppetukhov/filin/blob/main/docs/en/analyzer-rules.md#filin205", descriptor.HelpLinkUri);
        Assert.EndsWith(".", descriptor.MessageFormat.ToString(invariantCulture), StringComparison.Ordinal);
        Assert.DoesNotContain("{", descriptor.Title.ToString(invariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public void IsProjectorAttribute_HandlesMissingAttributeSymbols()
    {
        var compilation = GeneratorHarness.CreateCompilation("public sealed class Sample;");
        var projector = compilation.GetTypeByMetadataName("Filin.ProjectorAttribute")
            ?? throw new InvalidOperationException("ProjectorAttribute was not found.");
        var chained = compilation.GetTypeByMetadataName("Filin.ChainedProjectorAttribute")
            ?? throw new InvalidOperationException("ChainedProjectorAttribute was not found.");
        var unrelated = compilation.GetTypeByMetadataName("System.ObsoleteAttribute")
            ?? throw new InvalidOperationException("ObsoleteAttribute was not found.");
        var method = typeof(InvalidProjectorNameAnalyzer).GetMethod(
            "IsProjectorAttribute",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
            ?? throw new InvalidOperationException("Method 'IsProjectorAttribute' was not found.");

        Assert.True((bool)method.Invoke(null, [chained, null!, chained])!);
        Assert.False((bool)method.Invoke(null, [unrelated, projector, null!])!);
    }

    static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(string source)
    {
        var compilation = GeneratorHarness.CreateCompilation(source);

        Assert.Empty(compilation.GetDiagnostics(TestContext.Current.CancellationToken).Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));

        var diagnostics = await compilation
            .WithAnalyzers([new InvalidProjectorNameAnalyzer()])
            .GetAnalyzerDiagnosticsAsync(TestContext.Current.CancellationToken);

        return
        [
            .. diagnostics
                .Where(static diagnostic => diagnostic.Id == DiagnosticDescriptors.InvalidProjectorNameId)
                .OrderBy(static diagnostic => diagnostic.Location.SourceSpan.Start)
        ];
    }
}
