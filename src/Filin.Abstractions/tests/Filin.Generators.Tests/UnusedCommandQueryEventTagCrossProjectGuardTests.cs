using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

using Filin.CodeFixes;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace Filin.Generators.Tests;

public sealed class UnusedCommandQueryEventTagCrossProjectGuardTests
{
    const string ContractSource = """
        using System;
        using Filin;

        namespace BikeRental.UseCases;

        public sealed record RentBikeState;

        [EventTag("fixedTag")]
        public sealed partial record RentBike : ICommand<RentBikeState>
        {
            [EventTag("bike55")]
            public Guid BikeId { get; init; }

            [EventTag("member")]
            public Guid MemberId { get; init; }
        }
        """;

    const string GeneratedGetTags = """
        public sealed partial record RentBike
        {
            [global::System.CodeDom.Compiler.GeneratedCodeAttribute("Filin.Generators", "1.0")]
            public global::Filin.Tags GetTags() => default;
        }
        """;

    const string ProjectorMembers = """
        public static ProjectorId ProjectorId => new("RentBikeStateProjector");
        public static bool InMemoryOnly => false;
        public static ProjectionId GetProjectionId(Tags tags) => throw new NotImplementedException();
        public static DcbQuery GetQuery(Tags tags) => throw new NotImplementedException();
        public static RentBikeState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
        public static RentBikeState Project(DcbEventSequenced domainEvent, RentBikeState state) => throw new NotImplementedException();
        """;

    const string ProjectorSource = """
        using System;
        using BikeRental.UseCases;
        using Filin;

        namespace BikeRental.Projectors;

        [QueryTagParameters("member")]
        public sealed class RentBikeStateProjector : IProjector<RentBikeState>
        {
        //__PROJECTOR_MEMBERS__
        }
        """;

    [Fact]
    public async Task CrossProjectFix_TypeLevelFixedTag_OffersOnlyRemoveAndRemovesAttribute()
    {
        using var workspace = CreateWorkspace(ContractSource, GeneratedGetTags, CreateProjectorSource());
        var project = workspace.CurrentSolution.GetProject(workspace.ImplementationProjectId)
            ?? throw new InvalidOperationException("Project was not found.");
        var diagnostics = await GetDiagnosticsAsync(project);
        var diagnostic = diagnostics.Single(static diagnostic =>
            string.Equals(
                diagnostic.Properties[CommandQueryEventTagAnalysis.EventTagProperty],
                "fixedTag",
                StringComparison.Ordinal));

        Assert.Equal(
            bool.FalseString,
            diagnostic.Properties[CommandQueryEventTagAnalysis.EventTagIsDynamicProperty]);

        var implementationDocument = workspace.CurrentSolution.GetDocument(workspace.ImplementationDocumentId)
            ?? throw new InvalidOperationException("Document was not found.");
        var actions = await QueryTagTestHelper.GetActionsAsync(
            implementationDocument,
            diagnostic,
            new UnusedCommandQueryEventTagCodeFixProvider());

        var action = Assert.Single(actions);
        Assert.Equal(UnusedCommandQueryEventTagCodeFixProvider.RemoveEventTagEquivalenceKey, action.EquivalenceKey);

        var solution = await ApplyActionAsync(action);
        var contractDocument = solution.GetDocument(workspace.ContractDocumentId)
            ?? throw new InvalidOperationException("Contract document was not found.");
        var text = (await contractDocument.GetTextAsync(TestContext.Current.CancellationToken)).ToString();

        Assert.DoesNotContain("fixedTag", text, StringComparison.Ordinal);
        Assert.Contains("[EventTag(\"bike55\")]", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CrossProjectFix_PropertyLevelDynamicTag_OffersReplacementAndReplacesAttribute()
    {
        using var workspace = CreateWorkspace(ContractSource, GeneratedGetTags, CreateProjectorSource());
        var project = workspace.CurrentSolution.GetProject(workspace.ImplementationProjectId)
            ?? throw new InvalidOperationException("Project was not found.");
        var diagnostics = await GetDiagnosticsAsync(project);
        var diagnostic = diagnostics.Single(static diagnostic =>
            string.Equals(
                diagnostic.Properties[CommandQueryEventTagAnalysis.EventTagProperty],
                "bike55",
                StringComparison.Ordinal));

        Assert.Equal(
            bool.TrueString,
            diagnostic.Properties[CommandQueryEventTagAnalysis.EventTagIsDynamicProperty]);

        var implementationDocument = workspace.CurrentSolution.GetDocument(workspace.ImplementationDocumentId)
            ?? throw new InvalidOperationException("Document was not found.");
        var actions = await QueryTagTestHelper.GetActionsAsync(
            implementationDocument,
            diagnostic,
            new UnusedCommandQueryEventTagCodeFixProvider());

        Assert.Equal(2, actions.Count);
        Assert.Contains(actions, static action => action.EquivalenceKey == UnusedCommandQueryEventTagCodeFixProvider.RemoveEventTagEquivalenceKey);
        var action = Assert.Single(actions, static action =>
            action.EquivalenceKey == UnusedCommandQueryEventTagCodeFixProvider.ReplaceEventTagEquivalenceKeyPrefix + "member");

        var solution = await ApplyActionAsync(action);
        var contractDocument = solution.GetDocument(workspace.ContractDocumentId)
            ?? throw new InvalidOperationException("Contract document was not found.");
        var text = (await contractDocument.GetTextAsync(TestContext.Current.CancellationToken)).ToString();

        Assert.DoesNotContain("bike55", text, StringComparison.Ordinal);
        Assert.Contains("[EventTag(\"member\")]", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CrossProjectDiagnostic_WithIncompleteProperties_OffersNoFix()
    {
        using var workspace = CreateWorkspace(ContractSource, GeneratedGetTags, CreateProjectorSource());
        var implementationDocument = workspace.CurrentSolution.GetDocument(workspace.ImplementationDocumentId)
            ?? throw new InvalidOperationException("Document was not found.");
        var root = await GetRootAsync(implementationDocument);
        var declaration = root.DescendantNodes().OfType<ClassDeclarationSyntax>().Single();
        var missingMetadata = await CodeFixTestHelper.CreateDiagnosticAsync(
            implementationDocument,
            DiagnosticDescriptors.UnusedCommandQueryEventTagId,
            declaration.Identifier.Span,
            ImmutableDictionary<string, string?>.Empty.Add(
                CommandQueryEventTagAnalysis.TargetAssemblyNameProperty,
                "BikeRental.Contract"));
        var invalidDynamic = await CodeFixTestHelper.CreateDiagnosticAsync(
            implementationDocument,
            DiagnosticDescriptors.UnusedCommandQueryEventTagId,
            declaration.Identifier.Span,
            CreateCrossProjectProperties("bike55", "not-a-boolean"));

        var missingMetadataActions = await QueryTagTestHelper.GetActionsAsync(
            implementationDocument,
            missingMetadata,
            new UnusedCommandQueryEventTagCodeFixProvider());
        var invalidDynamicActions = await QueryTagTestHelper.GetActionsAsync(
            implementationDocument,
            invalidDynamic,
            new UnusedCommandQueryEventTagCodeFixProvider());

        Assert.Empty(missingMetadataActions);
        Assert.Empty(invalidDynamicActions);
    }

    [Fact]
    public async Task CrossProjectDiagnostic_WhenTagIsMissingInContract_OffersNoFix()
    {
        using var workspace = CreateWorkspace(ContractSource, GeneratedGetTags, CreateProjectorSource());
        var implementationDocument = workspace.CurrentSolution.GetDocument(workspace.ImplementationDocumentId)
            ?? throw new InvalidOperationException("Document was not found.");
        var root = await GetRootAsync(implementationDocument);
        var declaration = root.DescendantNodes().OfType<ClassDeclarationSyntax>().Single();
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            implementationDocument,
            DiagnosticDescriptors.UnusedCommandQueryEventTagId,
            declaration.Identifier.Span,
            CreateCrossProjectProperties("missingTag", bool.TrueString));

        var actions = await QueryTagTestHelper.GetActionsAsync(
            implementationDocument,
            diagnostic,
            new UnusedCommandQueryEventTagCodeFixProvider());

        Assert.Empty(actions);
    }

    [Fact]
    public async Task CrossProjectDiagnostic_SpanOutsideProjectorType_OffersOnlyRemove()
    {
        using var workspace = CreateWorkspace(ContractSource, GeneratedGetTags, CreateProjectorSource());
        var implementationDocument = workspace.CurrentSolution.GetDocument(workspace.ImplementationDocumentId)
            ?? throw new InvalidOperationException("Document was not found.");
        var root = await GetRootAsync(implementationDocument);
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            implementationDocument,
            DiagnosticDescriptors.UnusedCommandQueryEventTagId,
            root.GetFirstToken().Span,
            CreateCrossProjectProperties("bike55", bool.TrueString));

        var actions = await QueryTagTestHelper.GetActionsAsync(
            implementationDocument,
            diagnostic,
            new UnusedCommandQueryEventTagCodeFixProvider());

        var action = Assert.Single(actions);
        Assert.Equal(UnusedCommandQueryEventTagCodeFixProvider.RemoveEventTagEquivalenceKey, action.EquivalenceKey);
    }

    [Fact]
    public async Task CrossProjectDiagnostic_SpanInNonProjectorType_OffersOnlyRemove()
    {
        const string implementationSource = """
            using System;
            using BikeRental.UseCases;
            using Filin;

            namespace BikeRental.Projectors;

            public sealed class NotAProjector
            {
            }
            """;
        using var workspace = CreateWorkspace(ContractSource, GeneratedGetTags, implementationSource);
        var implementationDocument = workspace.CurrentSolution.GetDocument(workspace.ImplementationDocumentId)
            ?? throw new InvalidOperationException("Document was not found.");
        var root = await GetRootAsync(implementationDocument);
        var declaration = root.DescendantNodes().OfType<ClassDeclarationSyntax>().Single();
        var diagnostic = await CodeFixTestHelper.CreateDiagnosticAsync(
            implementationDocument,
            DiagnosticDescriptors.UnusedCommandQueryEventTagId,
            declaration.Identifier.Span,
            CreateCrossProjectProperties("bike55", bool.TrueString));

        var actions = await QueryTagTestHelper.GetActionsAsync(
            implementationDocument,
            diagnostic,
            new UnusedCommandQueryEventTagCodeFixProvider());

        var action = Assert.Single(actions);
        Assert.Equal(UnusedCommandQueryEventTagCodeFixProvider.RemoveEventTagEquivalenceKey, action.EquivalenceKey);
    }

    [Fact]
    public async Task RemoveCrossProjectEventTagAsync_WithMissingDocumentOrInvalidSpan_ReturnsSameSolution()
    {
        using var workspace = CreateWorkspace(ContractSource, GeneratedGetTags, CreateProjectorSource());
        var solution = workspace.CurrentSolution;
        var missingDocumentId = DocumentId.CreateNewId(workspace.ContractProjectId);

        var missingDocumentResult = await InvokeSolutionMethodAsync(
            "RemoveCrossProjectEventTagAsync",
            [solution, missingDocumentId, new TextSpan(0, 1), TestContext.Current.CancellationToken]);
        var invalidSpanResult = await InvokeSolutionMethodAsync(
            "RemoveCrossProjectEventTagAsync",
            [solution, workspace.ContractDocumentId, new TextSpan(0, 1), TestContext.Current.CancellationToken]);

        Assert.Same(solution, missingDocumentResult);
        Assert.Same(solution, invalidSpanResult);
    }

    [Fact]
    public async Task ReplaceCrossProjectEventTagAsync_WithMissingDocumentOrInvalidSpan_ReturnsSameSolution()
    {
        using var workspace = CreateWorkspace(ContractSource, GeneratedGetTags, CreateProjectorSource());
        var solution = workspace.CurrentSolution;
        var missingDocumentId = DocumentId.CreateNewId(workspace.ContractProjectId);

        var missingDocumentResult = await InvokeSolutionMethodAsync(
            "ReplaceCrossProjectEventTagAsync",
            [solution, missingDocumentId, new TextSpan(0, 1), "member", TestContext.Current.CancellationToken]);
        var invalidSpanResult = await InvokeSolutionMethodAsync(
            "ReplaceCrossProjectEventTagAsync",
            [solution, workspace.ContractDocumentId, new TextSpan(0, 1), "member", TestContext.Current.CancellationToken]);

        Assert.Same(solution, missingDocumentResult);
        Assert.Same(solution, invalidSpanResult);
    }

    static string CreateProjectorSource() =>
        ProjectorSource.Replace("//__PROJECTOR_MEMBERS__", ProjectorMembers, StringComparison.Ordinal);

    static ImmutableDictionary<string, string?> CreateCrossProjectProperties(string tag, string isDynamic) =>
        ImmutableDictionary<string, string?>.Empty
            .Add(CommandQueryEventTagAnalysis.TargetAssemblyNameProperty, "BikeRental.Contract")
            .Add(CommandQueryEventTagAnalysis.TargetTypeMetadataNameProperty, "BikeRental.UseCases.RentBike")
            .Add(CommandQueryEventTagAnalysis.EventTagProperty, tag)
            .Add(CommandQueryEventTagAnalysis.EventTagIsDynamicProperty, isDynamic);

    static async Task<Solution> ApplyActionAsync(CodeAction action)
    {
        var operations = await action.GetOperationsAsync(TestContext.Current.CancellationToken);

        return operations.OfType<ApplyChangesOperation>().Single().ChangedSolution;
    }

    static async Task<SyntaxNode> GetRootAsync(Document document) =>
        await document.GetSyntaxRootAsync(TestContext.Current.CancellationToken)
        ?? throw new InvalidOperationException("Syntax root was not created.");

    static async Task<Solution> InvokeSolutionMethodAsync(string methodName, object?[] arguments)
    {
        var method = typeof(UnusedCommandQueryEventTagCodeFixProvider).GetMethod(
            methodName,
            BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException($"Method '{methodName}' was not found.");
        var task = method.Invoke(null, arguments) as Task<Solution>
            ?? throw new InvalidOperationException($"Method '{methodName}' did not return a task.");

        return await task;
    }

    static async Task<ImmutableArray<Diagnostic>> GetDiagnosticsAsync(Project project)
    {
        var compilation = await project.GetCompilationAsync(TestContext.Current.CancellationToken)
            ?? throw new InvalidOperationException("Compilation was not created.");
        var errors = compilation.GetDiagnostics().Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).ToArray();

        Assert.True(errors.Length == 0, string.Join(Environment.NewLine, errors.Select(static diagnostic => diagnostic.ToString())));
        var diagnostics = await compilation
            .WithAnalyzers([new UnusedCommandQueryEventTagAnalyzer()])
            .GetAnalyzerDiagnosticsAsync();

        return
        [
            .. diagnostics
                .Where(static diagnostic => string.Equals(
                    diagnostic.Id,
                    DiagnosticDescriptors.UnusedCommandQueryEventTagId,
                    StringComparison.Ordinal))
                .OrderBy(static diagnostic => diagnostic.Location.SourceSpan.Start)
        ];
    }

    [SuppressMessage(
        "Reliability",
        "CA2000:Dispose objects before losing scope",
        Justification = "Ownership of the workspace is transferred to TestWorkspace.")]
    static TestWorkspace CreateWorkspace(string contractSource, string generatedSource, string implementationSource)
    {
        var workspace = new AdhocWorkspace();
        var contractProjectId = ProjectId.CreateNewId();
        var implementationProjectId = ProjectId.CreateNewId();
        var contractInfo = ProjectInfo.Create(
            contractProjectId,
            VersionStamp.Create(),
            "BikeRental.Contract",
            "BikeRental.Contract",
            LanguageNames.CSharp,
            compilationOptions: new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable),
            parseOptions: new CSharpParseOptions(LanguageVersion.Preview),
            metadataReferences: GeneratorHarness.MetadataReferences);
        _ = workspace.AddProject(contractInfo);
        _ = workspace.AddDocument(
            contractProjectId,
            "RentBike.cs",
            SourceText.From(contractSource));

        var generated = "// <auto-generated/>\nusing Filin;\nnamespace BikeRental.UseCases;\n" + generatedSource;
        _ = workspace.AddDocument(
            contractProjectId,
            "Generated.g.cs",
            SourceText.From(generated));

        var implementationInfo = ProjectInfo.Create(
            implementationProjectId,
            VersionStamp.Create(),
            "BikeRental",
            "BikeRental",
            LanguageNames.CSharp,
            compilationOptions: new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable),
            parseOptions: new CSharpParseOptions(LanguageVersion.Preview),
            metadataReferences: GeneratorHarness.MetadataReferences,
            projectReferences: [new ProjectReference(contractProjectId)]);
        _ = workspace.AddProject(implementationInfo);
        var implementationDocument = workspace.AddDocument(
            implementationProjectId,
            "RentBikeStateProjector.cs",
            SourceText.From(implementationSource));
        var contractDocumentId = workspace.CurrentSolution
            .GetProject(contractProjectId)!
            .Documents
            .Single(static document => document.Name == "RentBike.cs")
            .Id;

        return new TestWorkspace(
            workspace,
            contractProjectId,
            implementationProjectId,
            contractDocumentId,
            implementationDocument.Id);
    }

    sealed record TestWorkspace(
        AdhocWorkspace Workspace,
        ProjectId ContractProjectId,
        ProjectId ImplementationProjectId,
        DocumentId ContractDocumentId,
        DocumentId ImplementationDocumentId) : IDisposable
    {
        public Solution CurrentSolution => Workspace.CurrentSolution;

        public void Dispose() => Workspace.Dispose();
    }
}
