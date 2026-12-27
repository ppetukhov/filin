using System.Reflection;

using Filin.CodeFixes;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Filin.Generators.Tests;

public sealed class CodeFixDocumentCoverageTests
{
    [Fact]
    public async Task RegisterCodeFixes_WhenDocumentHasNoSyntaxRoot_DoesNothing()
    {
        using var workspace = new AdhocWorkspace();
        var document = CreateDocumentWithoutText(workspace);
        var diagnostic = Diagnostic.Create(DiagnosticDescriptors.InvalidProjectorName, Location.None, "Bad");
        var invalidNameActions = await GetActionsAsync(
            document,
            diagnostic,
            new InvalidProjectorNameCodeFixProvider());
        var projectorActions = await GetActionsAsync(
            document,
            diagnostic,
            new ProjectorCodeFixProvider());

        Assert.Empty(invalidNameActions);
        Assert.Empty(projectorActions);
    }

    [Fact]
    public async Task PrivateDocumentHelpers_WhenDocumentHasNoSyntaxRoot_ReturnOriginalDocument()
    {
        using var workspace = new AdhocWorkspace();
        var document = CreateDocumentWithoutText(workspace);
        var invalidProvider = typeof(InvalidProjectorNameCodeFixProvider);
        var projectorProvider = typeof(ProjectorCodeFixProvider);

        var replaceResult = await InvokeDocumentMethodAsync(
            invalidProvider,
            "ReplaceNameAsync",
            [document, null!, "Known", TestContext.Current.CancellationToken]);
        Assert.Same(document, replaceResult);

        var addResult = await InvokeDocumentMethodAsync(
            projectorProvider,
            "AddProjectorAttributeAsync",
            [document, null!, false, TestContext.Current.CancellationToken]);
        Assert.Same(document, addResult);

        var removeResult = await InvokeDocumentMethodAsync(
            projectorProvider,
            "RemoveProjectorAttributeAsync",
            [document, null!, null!, null!, TestContext.Current.CancellationToken]);
        Assert.Same(document, removeResult);

        var implementResult = await InvokeDocumentMethodAsync(
            projectorProvider,
            "ImplementProjectorInterfaceAsync",
            [document, null!, null!, false, TestContext.Current.CancellationToken]);
        Assert.Same(document, implementResult);
    }

    [Theory]
    [InlineData("Projector", "Projector")]
    [InlineData("ChainedProjector", "ChainedProjector")]
    public async Task RegisterInvalidNameCodeFixes_WhenOneAttributeTypeIsMissing_RegistersRemoveAndReplace(
        string declaredAttribute,
        string usedAttribute)
    {
        var source = $$"""
            using System;

            namespace Filin
            {
                [AttributeUsage(AttributeTargets.Class)]
                public sealed class {{declaredAttribute}}Attribute(string name) : Attribute;
            }

            namespace Sample
            {
                [Filin.{{usedAttribute}}("Bad\tName")]
                public sealed class KnownProjector;
            }
            """;
        using var workspace = new AdhocWorkspace();
        var document = CreateDocumentWithoutFilinAbstractions(workspace, source);
        var root = await document.GetSyntaxRootAsync(TestContext.Current.CancellationToken)
            ?? throw new InvalidOperationException("Syntax root was not created.");
        var literal = root.DescendantNodes().OfType<LiteralExpressionSyntax>().Single();
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            document,
            DiagnosticDescriptors.InvalidProjectorNameId,
            literal.Span);
        var actions = await GetActionsAsync(document, diagnostic, new InvalidProjectorNameCodeFixProvider());

        Assert.Contains(actions, static action => action.EquivalenceKey == InvalidProjectorNameCodeFixProvider.RemoveProjectorAttributeEquivalenceKey);
        Assert.Contains(actions, static action => action.EquivalenceKey == InvalidProjectorNameCodeFixProvider.ReplaceInvalidProjectorNameEquivalenceKey);
    }

    [Fact]
    public async Task RegisterMissingProjectorInterfaceCodeFixes_WhenSemanticModelIsMissing_RegistersOnlyRemove()
    {
        using var workspace = new AdhocWorkspace();
        var document = CreateDocumentWithoutText(workspace);
        var root = CSharpSyntaxTree.ParseText(
            """
            using Filin;

            [Projector("Known")]
            public sealed class NotAProjector;
            """,
            new CSharpParseOptions(LanguageVersion.Preview),
            cancellationToken: TestContext.Current.CancellationToken).GetRoot(TestContext.Current.CancellationToken);
        var attribute = root.DescendantNodes().OfType<AttributeSyntax>().Single();
        var diagnostic = Diagnostic.Create(
            DiagnosticDescriptors.MissingProjectorInterface,
            Location.Create(root.SyntaxTree, attribute.Span),
            "Sample.NotAProjector",
            "[Projector]",
            "Filin.IProjector<TState>");
        var actions = new List<Microsoft.CodeAnalysis.CodeActions.CodeAction>();
        var context = new CodeFixContext(
            document,
            attribute.Span,
            [diagnostic],
            (action, _) => actions.Add(action),
            TestContext.Current.CancellationToken);
        var method = typeof(ProjectorCodeFixProvider).GetMethod(
            "RegisterMissingProjectorInterfaceCodeFixesAsync",
            BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException("Method 'RegisterMissingProjectorInterfaceCodeFixesAsync' was not found.");

        var task = (Task)method.Invoke(null, [context, root, diagnostic])!;
        await task;

        var action = Assert.Single(actions);
        Assert.Equal(ProjectorCodeFixProvider.RemoveProjectorAttributeEquivalenceKey, action.EquivalenceKey);
    }

    static Document CreateDocumentWithoutFilinAbstractions(AdhocWorkspace workspace, string source)
    {
        var references = GeneratorHarness.MetadataReferences
            .Where(static reference =>
                reference is not PortableExecutableReference { FilePath: string path } ||
                !string.Equals(Path.GetFileName(path), "Filin.Abstractions.dll", StringComparison.OrdinalIgnoreCase));
        var projectInfo = ProjectInfo.Create(
            ProjectId.CreateNewId(),
            VersionStamp.Create(),
            "CustomProject",
            "CustomProject",
            LanguageNames.CSharp,
            compilationOptions: new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable),
            parseOptions: new CSharpParseOptions(LanguageVersion.Preview),
            metadataReferences: references);
        var project = workspace.AddProject(projectInfo);

        return project.AddDocument("Custom.cs", SourceText.From(source));
    }

    static Document CreateDocumentWithoutText(AdhocWorkspace workspace)
    {
        var project = workspace.AddProject("EmptyTextProject", "UnknownLanguage");

        return project.AddDocument("NullText.cs", SourceText.From(string.Empty));
    }

    static async Task<List<Microsoft.CodeAnalysis.CodeActions.CodeAction>> GetActionsAsync(
        Document document,
        Diagnostic diagnostic,
        CodeFixProvider provider)
    {
        var actions = new List<Microsoft.CodeAnalysis.CodeActions.CodeAction>();
        var context = new CodeFixContext(
            document,
            diagnostic,
            (action, _) => actions.Add(action),
            TestContext.Current.CancellationToken);

        await provider.RegisterCodeFixesAsync(context);

        return actions;
    }

    static async Task<Document> InvokeDocumentMethodAsync(Type providerType, string methodName, object?[] arguments)
    {
        var method = providerType.GetMethod(methodName, BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException($"Method '{methodName}' was not found.");
        var task = method.Invoke(null, arguments) as Task<Document>
            ?? throw new InvalidOperationException($"Method '{methodName}' did not return a task.");

        return await task;
    }

}
