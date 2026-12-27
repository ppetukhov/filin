using System.Collections.Immutable;

using Filin.CodeFixes;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Filin.Generators.Tests;

public sealed class ProjectorCodeFixGuardTests
{
    [Fact]
    public void FixableDiagnosticIds_MatchesAnalyzerSupportedDiagnostics()
    {
        var provider = new ProjectorCodeFixProvider();
        var analyzer = new ProjectorAttributeAnalyzer();
        ImmutableArray<string> analyzerDiagnosticIds = [.. analyzer.SupportedDiagnostics.Select(static diagnostic => diagnostic.Id)];

        Assert.Equal(provider.FixableDiagnosticIds, analyzerDiagnosticIds);
    }

    [Fact]
    public async Task RegisterCodeFixes_MissingInterfaceDiagnosticOnMalformedType_RegistersOnlyRemove()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [Projector("Known")]
            public sealed class
            {
            }
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var root = await GetRootAsync(document);
        var attribute = root.DescendantNodes().OfType<AttributeSyntax>().Single();
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.MissingProjectorInterfaceId,
            attribute.Span);
        var actions = await GetActionsAsync(document, diagnostic);

        Assert.Single(actions);
        Assert.Equal(ProjectorCodeFixProvider.RemoveProjectorAttributeEquivalenceKey, actions[0].EquivalenceKey);
    }

    [Fact]
    public async Task RegisterCodeFixes_MissingAttributeDiagnosticOutsideType_DoesNothing()
    {
        const string source = """
            namespace Sample;

            public sealed class Plain;
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var root = await GetRootAsync(document);
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.MissingProjectorAttributeId,
            root.GetFirstToken().Span);
        var actions = await GetActionsAsync(document, diagnostic);

        Assert.Empty(actions);
    }

    [Fact]
    public async Task RegisterCodeFixes_MissingInterfaceDiagnosticOutsideAttribute_DoesNothing()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [Projector("Known")]
            public sealed class NotAProjector;
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var root = await GetRootAsync(document);
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.MissingProjectorInterfaceId,
            root.GetFirstToken().Span);
        var actions = await GetActionsAsync(document, diagnostic);

        Assert.Empty(actions);
    }

    [Fact]
    public async Task RegisterCodeFixes_MissingInterfaceDiagnosticOnNonTypeAttribute_DoesNothing()
    {
        const string source = """
            using System;

            namespace Sample;

            public sealed class Plain
            {
                [Obsolete]
                public void Method() { }
            }
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var root = await GetRootAsync(document);
        var attribute = root.DescendantNodes().OfType<AttributeSyntax>().Single();
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.MissingProjectorInterfaceId,
            attribute.Span);
        var actions = await GetActionsAsync(document, diagnostic);

        Assert.Empty(actions);
    }

    [Fact]
    public async Task RegisterCodeFixes_UnresolvedChainedProjectorAttribute_RegistersChainedRemoval()
    {
        const string source = """
            namespace Sample;

            [ChainedProjector("Known")]
            public sealed class NotAProjector;
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var root = await GetRootAsync(document);
        var attribute = root.DescendantNodes().OfType<AttributeSyntax>().Single();
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.MissingProjectorInterfaceId,
            attribute.Span);
        var actions = await GetActionsAsync(document, diagnostic);

        Assert.Contains(actions, static action => action.EquivalenceKey == ProjectorCodeFixProvider.RemoveProjectorAttributeEquivalenceKey);
    }

    [Fact]
    public async Task RegisterCodeFixes_MissingAttributeWithoutFilinMetadata_RegistersProjectorAttribute()
    {
        const string source = """
            namespace Sample;

            public sealed class CreateCourseProjector : IChainedProjector<CourseState>;
            """;
        var compilation = CreateCompilationWithoutFilinAbstractions(source);
        var tree = compilation.SyntaxTrees.Single();
        var declaration = tree.GetRoot(TestContext.Current.CancellationToken).DescendantNodes().OfType<TypeDeclarationSyntax>().Single();

        using var workspace = new AdhocWorkspace();
        var project = workspace.AddProject("GuardProject", LanguageNames.CSharp);
        for (var i = 0; i < compilation.References.Count(); i++)
        {
            var reference = compilation.References.ElementAt(i);
            if (reference is PortableExecutableReference { FilePath: string path } && !string.IsNullOrEmpty(path))
            {
                _ = project.AddMetadataReference(MetadataReference.CreateFromFile(path));
            }
        }

        var document = project.AddDocument("Guard.cs", source);
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.MissingProjectorAttributeId,
            declaration.Identifier.Span);
        var actions = await GetActionsAsync(document, diagnostic);

        Assert.Contains(actions, static action => action.EquivalenceKey == ProjectorCodeFixProvider.AddProjectorAttributeEquivalenceKey);
    }

    [Theory]
    [InlineData("Course", "Course")]
    [InlineData("CourseProjector", "Course")]
    [InlineData("CourseState", "Course")]
    [InlineData("CourseStateProjector", "Course")]
    [InlineData("Projector", "")]
    [InlineData("State", "")]
    [InlineData("StateProjector", "")]
    public void GetProjectorName_TrimsProjectorAndStateSuffixes(string typeName, string expectedName)
    {
        Assert.Equal(expectedName, ProjectorCodeFixProvider.GetProjectorName(typeName));
    }

    [Fact]
    public void FindProjectorInterfaceCandidates_ReturnsEmpty_WhenDcbEventSequencedIsMissing()
    {
        var compilation = CreateCompilationWithoutFilinAbstractions("""
            namespace Sample;

            public sealed class Dummy;
            """);
        var dummyType = compilation.GetTypeByMetadataName("Sample.Dummy")
            ?? throw new InvalidOperationException("Dummy type was not found.");

        var candidates = ProjectorCodeFixProvider.FindProjectorInterfaceCandidates(dummyType, compilation);

        Assert.Empty(candidates);
    }

    [Fact]
    public void GetAttributeName_ReturnsGlobalName_WhenProjectorAttributeMetadataIsMissing()
    {
        var compilation = CreateCompilationWithoutFilinAbstractions("""
            namespace Sample;

            public sealed class CreateCourseProjector;
            """);
        var tree = compilation.SyntaxTrees.Single();
        var declaration = tree.GetRoot(TestContext.Current.CancellationToken).DescendantNodes().OfType<TypeDeclarationSyntax>().Single();
        var semanticModel = compilation.GetSemanticModel(tree);

        var attributeName = ProjectorCodeFixProvider.GetAttributeName(semanticModel, declaration);

        Assert.Equal("global::Filin.Projector", attributeName);
    }

    [Fact]
    public void GetProjectorInterfaceName_ReturnsGlobalName_WhenProjectorMetadataIsMissing()
    {
        var compilation = CreateCompilationWithoutFilinAbstractions("""
            namespace Sample;

            public sealed class CourseState;

            public sealed class Projector;
            """);
        var tree = compilation.SyntaxTrees.Single();
        var declaration = tree.GetRoot(TestContext.Current.CancellationToken).DescendantNodes().OfType<TypeDeclarationSyntax>().First();
        var semanticModel = compilation.GetSemanticModel(tree);
        var stateType = compilation.GetTypeByMetadataName("Sample.CourseState")
            ?? throw new InvalidOperationException("State type was not found.");

        var interfaceName = ProjectorCodeFixProvider.GetProjectorInterfaceName(
            semanticModel,
            declaration.SpanStart,
            stateType);

        Assert.Equal("global::Filin.IProjector<CourseState>", interfaceName);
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

    static async Task<SyntaxNode> GetRootAsync(Document document) =>
        await document.GetSyntaxRootAsync(TestContext.Current.CancellationToken)
        ?? throw new InvalidOperationException("Syntax root was not created.");

    static async Task<List<CodeAction>> GetActionsAsync(Document document, Diagnostic diagnostic) =>
        await GetActionsAsync(document, [diagnostic]);

    static async Task<List<CodeAction>> GetActionsAsync(Document document, ImmutableArray<Diagnostic> diagnostics)
    {
        var actions = new List<CodeAction>();
        var span = diagnostics.IsDefaultOrEmpty ? default : diagnostics[0].Location.SourceSpan;
        var codeFixContext = new CodeFixContext(
            document,
            span,
            diagnostics,
            (action, _) => actions.Add(action),
            TestContext.Current.CancellationToken);

        await new ProjectorCodeFixProvider().RegisterCodeFixesAsync(codeFixContext);

        return actions;
    }
}
