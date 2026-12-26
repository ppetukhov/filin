using System.Collections.Immutable;
using System.Globalization;

using Filin.CodeFixes;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Filin.Generators.Tests;

public sealed class UnusedCommandQueryEventTagCrossProjectTests
{
    const string ContractSource = """
        using System;
        using Filin;

        namespace BikeRental.UseCases;

        public sealed record RentBikeState;

        public sealed partial record RentBike(
            [EventTag("bike55")] Guid BikeId,
            [EventTag("member")] Guid MemberId) : ICommand<RentBikeState>;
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
    public async Task ReferencedCommandWithUnusedTag_ReportsDiagnosticOnSourceProjector()
    {
        using var workspace = CreateWorkspace(
            ContractSource,
            GeneratedGetTags,
            ProjectorSource.Replace("//__PROJECTOR_MEMBERS__", ProjectorMembers, StringComparison.Ordinal));

        var diagnostics = await AnalyzeAsync(workspace, workspace.ImplementationProjectId);
        var diagnostic = Assert.Single(diagnostics);

        Assert.Equal(DiagnosticDescriptors.UnusedCommandQueryEventTagId, diagnostic.Id);
        Assert.Equal("bike55", diagnostic.Properties[CommandQueryEventTagAnalysis.EventTagProperty]);
        Assert.Equal("BikeRental.Contract", diagnostic.Properties[CommandQueryEventTagAnalysis.TargetAssemblyNameProperty]);
        Assert.Equal("BikeRental.UseCases.RentBike", diagnostic.Properties[CommandQueryEventTagAnalysis.TargetTypeMetadataNameProperty]);
        Assert.Equal(bool.TrueString, diagnostic.Properties[CommandQueryEventTagAnalysis.EventTagIsDynamicProperty]);
        Assert.Contains("[EventTag(\"bike55\")]", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.Contains("BikeRental.UseCases.RentBike", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);

        var span = diagnostic.Location.SourceSpan;
        var implementationDocument = workspace.CurrentSolution.GetDocument(workspace.ImplementationDocumentId)!;
        var text = (await implementationDocument.GetTextAsync(TestContext.Current.CancellationToken)).ToString();

        Assert.Equal("RentBikeStateProjector", text.Substring(span.Start, span.Length));
    }

    [Fact]
    public async Task ReferencedCommandWithUsedTags_ReportsNoDiagnostic()
    {
        var source = ProjectorSource
            .Replace("//__PROJECTOR_MEMBERS__", ProjectorMembers, StringComparison.Ordinal)
            .Replace("[QueryTagParameters(\"member\")]", "[QueryTagParameters(\"bike\", \"member\")]", StringComparison.Ordinal);

        using var workspace = CreateWorkspace(
            ContractSource.Replace("bike55", "bike", StringComparison.Ordinal),
            GeneratedGetTags,
            source);

        Assert.Empty(await AnalyzeAsync(workspace, workspace.ImplementationProjectId));
    }

    [Fact]
    public async Task ReferencedCommandWithFrom_ReportsOnlyUnusedTag()
    {
        var source = ProjectorSource
            .Replace("//__PROJECTOR_MEMBERS__", ProjectorMembers, StringComparison.Ordinal)
            .Replace("[QueryTagParameters(\"member\")]", "[QueryTagParameters(\"member\", From = \"member\")]", StringComparison.Ordinal);

        using var workspace = CreateWorkspace(ContractSource, GeneratedGetTags, source);

        var diagnostic = Assert.Single(await AnalyzeAsync(workspace, workspace.ImplementationProjectId));

        Assert.Contains("[EventTag(\"bike55\")]", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ReferencedCommandWithUserGetTags_IsSkipped()
    {
        const string userGetTags = """
            public sealed partial record RentBike
            {
                public global::Filin.Tags GetTags() => default;
            }
            """;

        using var workspace = CreateWorkspace(ContractSource, userGetTags, ProjectorSource.Replace("//__PROJECTOR_MEMBERS__", ProjectorMembers, StringComparison.Ordinal));

        Assert.Empty(await AnalyzeAsync(workspace, workspace.ImplementationProjectId));
    }

    [Fact]
    public async Task CrossProjectFix_ReplacesTagInReferencedContractDocument()
    {
        using var workspace = CreateWorkspace(
            ContractSource,
            GeneratedGetTags,
            ProjectorSource.Replace("//__PROJECTOR_MEMBERS__", ProjectorMembers, StringComparison.Ordinal));

        var solution = await ApplyFixAsync(
            workspace,
            static action => action.EquivalenceKey == UnusedCommandQueryEventTagCodeFixProvider.ReplaceEventTagEquivalenceKeyPrefix + "member");
        var contractDocument = solution.GetDocument(workspace.ContractDocumentId!)!;
        var contractText = (await contractDocument.GetTextAsync(TestContext.Current.CancellationToken)).ToString();

        Assert.Contains("[EventTag(\"member\")]", contractText, StringComparison.Ordinal);
        Assert.DoesNotContain("bike55", contractText, StringComparison.Ordinal);

        var project = solution.GetProject(workspace.ImplementationProjectId)!;
        var diagnostics = await GetDiagnosticsAsync(project);
        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task CrossProjectFix_RemovesAttributeFromReferencedContractDocument()
    {
        using var workspace = CreateWorkspace(
            ContractSource,
            GeneratedGetTags,
            ProjectorSource.Replace("//__PROJECTOR_MEMBERS__", ProjectorMembers, StringComparison.Ordinal));

        var solution = await ApplyFixAsync(
            workspace,
            static action => action.EquivalenceKey == UnusedCommandQueryEventTagCodeFixProvider.RemoveEventTagEquivalenceKey);
        var contractDocument = solution.GetDocument(workspace.ContractDocumentId!)!;
        var contractText = (await contractDocument.GetTextAsync(TestContext.Current.CancellationToken)).ToString();

        Assert.DoesNotContain("bike55", contractText, StringComparison.Ordinal);

        var project = solution.GetProject(workspace.ImplementationProjectId)!;
        var diagnostics = await GetDiagnosticsAsync(project);
        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task DiagnosticForCommandFromMetadataReference_OffersNoFix()
    {
        var reference = QueryTagTestHelper.CreateReference(
            ContractSource + "\n" + GeneratedGetTags,
            "BikeRental.Contract");
        using var workspace = CreateWorkspace(
            reference,
            ProjectorSource.Replace("//__PROJECTOR_MEMBERS__", ProjectorMembers, StringComparison.Ordinal));

        var diagnostics = await AnalyzeAsync(workspace, workspace.ImplementationProjectId);
        var diagnostic = Assert.Single(diagnostics);
        var implementationDocument = workspace.CurrentSolution.GetDocument(workspace.ImplementationDocumentId)!;
        var actions = await QueryTagTestHelper.GetActionsAsync(
            implementationDocument,
            diagnostic,
            new UnusedCommandQueryEventTagCodeFixProvider());

        Assert.Empty(actions);
    }

    static async Task<Solution> ApplyFixAsync(TestWorkspace workspace, Func<CodeAction, bool> selector)
    {
        var project = workspace.CurrentSolution.GetProject(workspace.ImplementationProjectId)!;
        var diagnostics = await GetDiagnosticsAsync(project);
        var diagnostic = Assert.Single(diagnostics);
        var implementationDocument = workspace.CurrentSolution.GetDocument(workspace.ImplementationDocumentId)!;
        var actions = await QueryTagTestHelper.GetActionsAsync(
            implementationDocument,
            diagnostic,
            new UnusedCommandQueryEventTagCodeFixProvider());
        var action = actions.Single(selector);
        var operations = await action.GetOperationsAsync(TestContext.Current.CancellationToken);

        return operations.OfType<ApplyChangesOperation>().Single().ChangedSolution;
    }

    static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(TestWorkspace workspace, ProjectId projectId)
    {
        var project = workspace.CurrentSolution.GetProject(projectId)
            ?? throw new InvalidOperationException("Project was not found.");

        return await GetDiagnosticsAsync(project);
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

    static TestWorkspace CreateWorkspace(string contractSource, string generatedSource, string implementationSource) =>
        CreateWorkspaceCore(contractSource, generatedSource, implementationSource, metadataReference: null);

    static TestWorkspace CreateWorkspace(MetadataReference contractReference, string implementationSource) =>
        CreateWorkspaceCore(null, null, implementationSource, metadataReference: contractReference);

    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Reliability",
        "CA2000:Dispose objects before losing scope",
        Justification = "Ownership of the workspace is transferred to TestWorkspace.")]
    static TestWorkspace CreateWorkspaceCore(
        string? contractSource,
        string? generatedSource,
        string implementationSource,
        MetadataReference? metadataReference)
    {
        var workspace = new AdhocWorkspace();
        var contractProjectId = ProjectId.CreateNewId();
        var implementationProjectId = ProjectId.CreateNewId();
        ProjectReference? projectReference = null;

        if (contractSource is not null)
        {
            var contractInfo = ProjectInfo.Create(
                contractProjectId,
                VersionStamp.Create(),
                "BikeRental.Contract",
                "BikeRental.Contract",
                LanguageNames.CSharp,
                compilationOptions: new Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions(
                    OutputKind.DynamicallyLinkedLibrary,
                    nullableContextOptions: NullableContextOptions.Enable),
                parseOptions: new Microsoft.CodeAnalysis.CSharp.CSharpParseOptions(Microsoft.CodeAnalysis.CSharp.LanguageVersion.Preview),
                metadataReferences: GeneratorHarness.MetadataReferences);
            _ = workspace.AddProject(contractInfo);
            _ = workspace.AddDocument(
                contractProjectId,
                "RentBike.cs",
                Microsoft.CodeAnalysis.Text.SourceText.From(contractSource));

            if (generatedSource is not null)
            {
                var generated = "// <auto-generated/>\nusing Filin;\nnamespace BikeRental.UseCases;\n" + generatedSource;
                _ = workspace.AddDocument(
                    contractProjectId,
                    "Generated.g.cs",
                    Microsoft.CodeAnalysis.Text.SourceText.From(generated));
            }

            projectReference = new ProjectReference(contractProjectId);
        }

        var metadataReferences = metadataReference is not null
            ? GeneratorHarness.MetadataReferences.Add(metadataReference)
            : GeneratorHarness.MetadataReferences;
        var implementationInfo = ProjectInfo.Create(
            implementationProjectId,
            VersionStamp.Create(),
            "BikeRental",
            "BikeRental",
            LanguageNames.CSharp,
            compilationOptions: new Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable),
            parseOptions: new Microsoft.CodeAnalysis.CSharp.CSharpParseOptions(Microsoft.CodeAnalysis.CSharp.LanguageVersion.Preview),
            metadataReferences: metadataReferences,
            projectReferences: projectReference is null ? [] : [projectReference]);
        _ = workspace.AddProject(implementationInfo);
        var implementationDocument = workspace.AddDocument(
            implementationProjectId,
            "RentBikeStateProjector.cs",
            Microsoft.CodeAnalysis.Text.SourceText.From(implementationSource));
        var contractDocumentId = contractSource is not null
            ? workspace.CurrentSolution
                .GetProject(contractProjectId)!
                .Documents
                .Single(static document => document.Name == "RentBike.cs")
                .Id
            : null;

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
        DocumentId? ContractDocumentId,
        DocumentId ImplementationDocumentId) : IDisposable
    {
        public Solution CurrentSolution => Workspace.CurrentSolution;

        public void Dispose() => Workspace.Dispose();
    }
}
