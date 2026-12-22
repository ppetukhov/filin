using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Filin.Generators.Tests;

sealed record GeneratedSource(string HintName, string Text);

sealed record GeneratorRunResult(
    ImmutableArray<GeneratedSource> Sources,
    Compilation OutputCompilation,
    ImmutableArray<Diagnostic> Diagnostics)
{
    public IEnumerable<Diagnostic> CompilationErrors =>
        OutputCompilation.GetDiagnostics().Where(static d => d.Severity == DiagnosticSeverity.Error);
}

static class GeneratorHarness
{
    const string DefaultAssemblyName = "Filin.Generators.Tests.Sample";

    const string ImplicitUsingsSource = """
        global using System;
        global using System.Collections.Generic;
        global using System.IO;
        global using System.Linq;
        global using System.Net.Http;
        global using System.Threading;
        global using System.Threading.Tasks;
        """;

    internal static readonly ImmutableArray<MetadataReference> MetadataReferences = CreateMetadataReferences();

    public static GeneratorRunResult Run(
        string source,
        string assemblyName = DefaultAssemblyName,
        IReadOnlyDictionary<string, string>? buildProperties = null,
        bool includeImplicitUsings = true)
    {
        var parseOptions = new CSharpParseOptions(LanguageVersion.Preview);
        var compilation = CreateCompilation(source, assemblyName, includeImplicitUsings);

        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: [new CodeGenerator().AsSourceGenerator()],
            additionalTexts: null,
            parseOptions: parseOptions,
            optionsProvider: new TestAnalyzerConfigOptionsProvider(buildProperties ?? new Dictionary<string, string>()));

        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);

        var runResult = driver.GetRunResult();

        var generatedSources = runResult
            .Results
            .SelectMany(static result => result.GeneratedSources)
            .Select(static source => new GeneratedSource(source.HintName, source.SourceText.ToString()))
            .OrderBy(static source => source.HintName, StringComparer.Ordinal)
            .ToImmutableArray();

        var diagnostics = runResult
            .Results
            .SelectMany(static result => result.Diagnostics)
            .ToImmutableArray();

        return new GeneratorRunResult(generatedSources, outputCompilation, diagnostics);
    }

    internal static CSharpCompilation CreateCompilation(
        string source,
        string assemblyName = DefaultAssemblyName,
        bool includeImplicitUsings = true)
    {
        var parseOptions = new CSharpParseOptions(LanguageVersion.Preview);
        var syntaxTrees = new List<SyntaxTree>(capacity: 2);

        if (includeImplicitUsings)
        {
            syntaxTrees.Add(CSharpSyntaxTree.ParseText(ImplicitUsingsSource, parseOptions, path: "ImplicitUsings.cs"));
        }

        syntaxTrees.Add(CSharpSyntaxTree.ParseText(source, parseOptions, path: "TestSource.cs"));

        return CSharpCompilation.Create(
            assemblyName,
            syntaxTrees,
            MetadataReferences,
            new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable));
    }

    static ImmutableArray<MetadataReference> CreateMetadataReferences()
    {
        var trustedPlatformAssemblies = (string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")
            ?? throw new InvalidOperationException("TRUSTED_PLATFORM_ASSEMBLIES is not available.");

        var abstractionsAssembly = typeof(ProjectorId).Assembly;

        return
        [
            .. trustedPlatformAssemblies
                .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
                .Where(path => !string.Equals(Path.GetFileName(path), abstractionsAssembly.GetName().Name + ".dll", StringComparison.OrdinalIgnoreCase))
                .Select(static path => MetadataReference.CreateFromFile(path)),
            MetadataReference.CreateFromFile(abstractionsAssembly.Location),
        ];
    }

    sealed class TestAnalyzerConfigOptionsProvider(IReadOnlyDictionary<string, string> buildProperties) : AnalyzerConfigOptionsProvider
    {
        readonly TestAnalyzerConfigOptions _globalOptions = new(buildProperties);
        readonly TestAnalyzerConfigOptions _emptyOptions = new(new Dictionary<string, string>());

        public override AnalyzerConfigOptions GlobalOptions => _globalOptions;

        public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) => _emptyOptions;

        public override AnalyzerConfigOptions GetOptions(AdditionalText textFile) => _emptyOptions;
    }

    sealed class TestAnalyzerConfigOptions(IReadOnlyDictionary<string, string> values) : AnalyzerConfigOptions
    {
        public override bool TryGetValue(string key, [NotNullWhen(true)] out string? value)
        {
            var normalizedKey = key.StartsWith("build_property.", StringComparison.Ordinal)
                ? key["build_property.".Length..]
                : key;

            return values.TryGetValue(normalizedKey, out value);
        }
    }
}
