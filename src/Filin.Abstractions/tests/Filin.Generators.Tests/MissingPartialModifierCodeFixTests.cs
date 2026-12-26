using System.Collections.Immutable;
using System.Globalization;

using Filin.CodeFixes;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Filin.Generators.Tests;

public sealed class MissingPartialModifierCodeFixTests
{
    [Fact]
    public async Task Fix_AddsPartialToAttributedQueryType()
    {
        const string source = """
            using Filin;

            namespace Sample.Queries;

            [QueryEventTypes("CourseCreated")]
            public sealed class NonPartialQuery
            {
                public static ProjectorId ProjectorId => new("query");
                public static bool InMemoryOnly => false;
            }
            """;

        var result = await ApplyFixAsync(source);

        Assert.Contains("public sealed partial class NonPartialQuery", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task Fix_AddsPartialToProjector()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample.Projectors;

            [Projector("some-projector")]
            public sealed class NonPartialProjector : IProjector<ProjectorState>
            {
                public static ProjectionId GetProjectionId(Tags tags) => throw new NotImplementedException();
                public static DcbQuery GetQuery(Tags tags) => throw new NotImplementedException();
                public static ProjectorState Project(DcbEventSequenced domainEvent, ProjectorState state) => throw new NotImplementedException();
                public static ProjectorState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
            }

            public sealed record ProjectorState;
            """;

        var result = await ApplyFixAsync(source);

        Assert.Contains("public sealed partial class NonPartialProjector", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task Fix_AddsPartialToTargetAndAllNonPartialContainingTypes()
    {
        const string source = """
            using Filin;

            namespace Sample.Queries;

            public sealed class Outer
            {
                public sealed partial class Middle
                {
                    [QueryEventTypes("CourseCreated")]
                    public sealed class Inner
                    {
                        public static ProjectorId ProjectorId => new("inner");
                        public static bool InMemoryOnly => false;
                    }
                }
            }
            """;

        var result = await ApplyFixAsync(source);
        var text = NormalizeNewLines(result.Text);

        Assert.Contains("public sealed partial class Outer", text, StringComparison.Ordinal);
        Assert.Contains("public sealed partial class Middle", text, StringComparison.Ordinal);
        Assert.Equal(1, CountOccurrences(text, "partial class Middle"));
        Assert.Contains("public sealed partial class Inner", text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task Fix_PreservesDocumentationAttributesAndModifiers()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample.Queries;

            /// <summary>
            /// Reads course data.
            /// </summary>
            [Obsolete]
            [QueryTagParameters("course")]
            public sealed class NonPartialQuery
            {
                public static ProjectorId ProjectorId => new("query");
                public static bool InMemoryOnly => false;
            }
            """;

        var result = await ApplyFixAsync(source);
        var text = NormalizeNewLines(result.Text);

        Assert.Contains("/// <summary>\n/// Reads course data.\n/// </summary>", text, StringComparison.Ordinal);
        Assert.Contains("[Obsolete]", text, StringComparison.Ordinal);
        Assert.Contains("[QueryTagParameters(\"course\")]", text, StringComparison.Ordinal);
        Assert.Contains("public sealed partial class NonPartialQuery", text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task Fix_SupportsRecordStruct()
    {
        const string source = """
            using Filin;

            namespace Sample.Tags;

            public readonly record struct NonPartialCommand : ICommand<object>;
            """;

        var result = await ApplyFixAsync(source);

        Assert.Contains("public readonly partial record struct NonPartialCommand", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task FixAll_AddsPartialToAllTypesInDocument()
    {
        const string source = """
            using Filin;

            namespace Sample.Queries;

            public sealed class Outer
            {
                [QueryEventTypes("FirstCreated")]
                public sealed class First
                {
                    public static ProjectorId ProjectorId => new("first");
                    public static bool InMemoryOnly => false;
                }

                [QueryTags("second")]
                public sealed class Second
                {
                    public static ProjectorId ProjectorId => new("second");
                    public static bool InMemoryOnly => false;
                }
            }
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnostics = await GetDiagnosticsAsync(document, requireCompilationSuccess: false);

        Assert.Equal(2, diagnostics.Length);

        var provider = new MissingPartialModifierCodeFixProvider();
        var fixAllProvider = provider.GetFixAllProvider();
        var fixAllContext = new FixAllContext(
            document,
            provider,
            FixAllScope.Document,
            MissingPartialModifierCodeFixProvider.AddPartialModifierEquivalenceKey,
            [DiagnosticDescriptors.MissingPartialModifierId],
            new DocumentDiagnosticProvider(diagnostics),
            TestContext.Current.CancellationToken);
        var codeAction = await fixAllProvider.GetFixAsync(fixAllContext);

        Assert.NotNull(codeAction);

        var operations = await codeAction.GetOperationsAsync(TestContext.Current.CancellationToken);
        var changedSolution = operations.OfType<ApplyChangesOperation>().Single().ChangedSolution;
        var changedDocument = changedSolution.GetDocument(document.Id)
            ?? throw new InvalidOperationException("Fixed document was not found.");
        var text = NormalizeNewLines((await changedDocument.GetTextAsync(TestContext.Current.CancellationToken)).ToString());

        Assert.Equal(1, CountOccurrences(text, "partial class Outer"));
        Assert.Contains("public sealed partial class First", text, StringComparison.Ordinal);
        Assert.Contains("public sealed partial class Second", text, StringComparison.Ordinal);
        Assert.Empty(await GetDiagnosticsAsync(changedDocument));
    }

    [Fact]
    public async Task RegisterCodeFixes_DoesNotOfferActionForNonTypeLocation()
    {
        const string source = """
            namespace Sample;

            public sealed class Plain
            {
                public void Method() { }
            }
            """;

        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var root = await document.GetSyntaxRootAsync(TestContext.Current.CancellationToken);
        var method = root!.DescendantNodes().OfType<MethodDeclarationSyntax>().Single();
        var diagnostic = Diagnostic.Create(
            DiagnosticDescriptors.MissingPartialModifier,
            method.Identifier.GetLocation(),
            "Sample.Plain",
            "IWithQueryTags");

        var actions = await GetActionsAsync(document, diagnostic);

        Assert.Empty(actions);
    }

    [Fact]
    public void FixAllProvider_UsesBatchFixer()
    {
        var provider = new MissingPartialModifierCodeFixProvider();

        Assert.Same(WellKnownFixAllProviders.BatchFixer, provider.GetFixAllProvider());
    }

    [Fact]
    public void FixableDiagnosticIds_ContainsMissingPartialModifierId()
    {
        var provider = new MissingPartialModifierCodeFixProvider();

        Assert.Equal([DiagnosticDescriptors.MissingPartialModifierId], provider.FixableDiagnosticIds);
    }

    [Theory]
    [InlineData("ru", "Добавить модификатор partial")]
    [InlineData("en", "Add 'partial' modifier")]
    [InlineData("de", "Add 'partial' modifier")]
    public void FixTitle_IsLocalizedWithEnglishFallback(string cultureName, string expectedTitle)
    {
        var originalCulture = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);

            Assert.Equal(expectedTitle, Localization.AddPartialModifierTitle);
        }
        finally
        {
            CultureInfo.CurrentUICulture = originalCulture;
        }
    }

    static Task<FixResult> ApplyFixAsync(string source) =>
        ApplyFixAsync(source, MissingPartialModifierCodeFixProvider.AddPartialModifierEquivalenceKey);

    static async Task<FixResult> ApplyFixAsync(string source, string equivalenceKey)
    {
        using var workspace = new AdhocWorkspace();
        var document = CreateDocument(workspace, source);
        var diagnostics = await GetDiagnosticsAsync(document, requireCompilationSuccess: false);
        var diagnostic = Assert.Single(diagnostics);
        var actions = await GetActionsAsync(document, diagnostic);
        var codeAction = actions.Single(action => action.EquivalenceKey == equivalenceKey);
        var operations = await codeAction.GetOperationsAsync(TestContext.Current.CancellationToken);
        var changedSolution = operations.OfType<ApplyChangesOperation>().Single().ChangedSolution;
        var changedDocument = changedSolution.GetDocument(document.Id)
            ?? throw new InvalidOperationException("Fixed document was not found.");
        var text = (await changedDocument.GetTextAsync(TestContext.Current.CancellationToken)).ToString();
        var remainingDiagnostics = await GetDiagnosticsAsync(changedDocument);

        return new FixResult(text, remainingDiagnostics);
    }

    static async Task<List<CodeAction>> GetActionsAsync(Document document, Diagnostic diagnostic)
    {
        var actions = new List<CodeAction>();
        var codeFixContext = new CodeFixContext(
            document,
            diagnostic,
            (action, _) => actions.Add(action),
            TestContext.Current.CancellationToken);

        await new MissingPartialModifierCodeFixProvider().RegisterCodeFixesAsync(codeFixContext);

        return actions;
    }

    static Document CreateDocument(AdhocWorkspace workspace, string source)
    {
        var projectInfo = ProjectInfo.Create(
            ProjectId.CreateNewId(),
            VersionStamp.Create(),
            "TestProject",
            "TestProject",
            LanguageNames.CSharp,
            compilationOptions: new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable),
            parseOptions: new CSharpParseOptions(LanguageVersion.Preview),
            metadataReferences: GeneratorHarness.MetadataReferences);
        var project = workspace.AddProject(projectInfo);

        return workspace.AddDocument(project.Id, "TestSource.cs", SourceText.From(source));
    }

    static async Task<ImmutableArray<Diagnostic>> GetDiagnosticsAsync(
        Document document,
        bool requireCompilationSuccess = true)
    {
        var compilation = await document.Project.GetCompilationAsync(TestContext.Current.CancellationToken)
            ?? throw new InvalidOperationException("Compilation was not created.");
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: [new CodeGenerator().AsSourceGenerator()],
            additionalTexts: null,
            parseOptions: (CSharpParseOptions)compilation.SyntaxTrees.First().Options);
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out _);
        var diagnostics = driver.GetRunResult().Results.SelectMany(static result => result.Diagnostics).ToImmutableArray();

        if (requireCompilationSuccess)
        {
            Assert.Empty(outputCompilation.GetDiagnostics().Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));
        }

        return diagnostics;
    }

    static int CountOccurrences(string value, string search)
    {
        var count = 0;
        var index = 0;

        while ((index = value.IndexOf(search, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += search.Length;
        }

        return count;
    }

    static string NormalizeNewLines(string value) => value.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');

    sealed record FixResult(string Text, ImmutableArray<Diagnostic> RemainingDiagnostics);

    sealed class DocumentDiagnosticProvider(ImmutableArray<Diagnostic> diagnostics) : FixAllContext.DiagnosticProvider
    {
        public override Task<IEnumerable<Diagnostic>> GetAllDiagnosticsAsync(Project project, CancellationToken cancellationToken) =>
            Task.FromResult<IEnumerable<Diagnostic>>(diagnostics);

        public override Task<IEnumerable<Diagnostic>> GetDocumentDiagnosticsAsync(Document document, CancellationToken cancellationToken) =>
            Task.FromResult<IEnumerable<Diagnostic>>(diagnostics);

        public override Task<IEnumerable<Diagnostic>> GetProjectDiagnosticsAsync(Project project, CancellationToken cancellationToken) =>
            Task.FromResult<IEnumerable<Diagnostic>>([]);
    }
}
