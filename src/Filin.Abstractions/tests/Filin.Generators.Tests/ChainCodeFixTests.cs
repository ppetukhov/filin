using System.Collections.Immutable;

using Filin.CodeFixes;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace Filin.Generators.Tests;

public sealed class ChainCodeFixTests
{
    const string ChainMembers = """
        public static ProjectorId ProjectorId => new("Course");
        public static bool InMemoryOnly => true;
        public static ProjectionId GetProjectionId(Tags tags) => throw new NotImplementedException();
        public static DcbQuery GetQuery(Tags tags) => throw new NotImplementedException();
        public static CourseState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
        public static CourseState Project(DcbEventSequenced domainEvent, CourseState state) => throw new NotImplementedException();
        """;

    [Fact]
    public async Task MissingChainedProjectorAttribute_AddsChainedProjectorAttribute()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            public sealed partial class CreateCourseProjector : IChainedProjector<CourseState>
            {
            //__MEMBERS__
            }

            public sealed record CourseState;
            """;

        var (text, remaining) = await ApplyProjectorFixAsync(
            source,
            ProjectorCodeFixProvider.AddProjectorAttributeEquivalenceKey,
            "Add [ChainedProjector] attribute");

        var normalized = NormalizeNewLines(text);
        Assert.Contains("[ChainedProjector(\"CreateCourse\")]\npublic sealed partial class CreateCourseProjector", normalized, StringComparison.Ordinal);
        Assert.DoesNotContain("[Projector(", normalized, StringComparison.Ordinal);
        Assert.Empty(remaining);
    }

    [Fact]
    public async Task ChainedProjectorWithoutInterface_ImplementsChainedProjectorInterface()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            [ChainedProjector("Course")]
            public sealed partial class CreateCourseProjector
            {
            //__MEMBERS__
            }

            public sealed record CourseState;
            """;

        var (text, remaining) = await ApplyProjectorFixAsync(
            source,
            ProjectorCodeFixProvider.ImplementProjectorInterfaceEquivalenceKeyPrefix,
            "Implement IChainedProjector<CourseState>");

        Assert.Contains("IChainedProjector<CourseState>", NormalizeNewLines(text), StringComparison.Ordinal);
        Assert.Empty(remaining);
    }

    [Fact]
    public async Task InvalidChainedProjectorName_ReplacesNameAndMovesVersion()
    {
        const string replaceSource = """
            using Filin;

            namespace Sample;

            [ChainedProjector(" Known ")]
            public sealed class KnownProjector;
            """;

        var replaced = await ApplyInvalidNameFixAsync(
            replaceSource,
            InvalidProjectorNameCodeFixProvider.ReplaceInvalidProjectorNameEquivalenceKey,
            "Replace with projector name 'Known'");
        Assert.Contains("[ChainedProjector(\"Known\")]", NormalizeNewLines(replaced.Text), StringComparison.Ordinal);
        Assert.Empty(replaced.RemainingDiagnostics);

        const string versionSource = """
            using Filin;

            namespace Sample;

            [ChainedProjector("Known@1")]
            public sealed class KnownProjector;
            """;

        var moved = await ApplyInvalidNameFixAsync(
            versionSource,
            InvalidProjectorNameCodeFixProvider.MoveProjectorVersionToArgumentEquivalenceKey,
            "Move version to the [ChainedProjector] argument");
        Assert.Contains("[ChainedProjector(\"Known\", 1)]", NormalizeNewLines(moved.Text), StringComparison.Ordinal);
        Assert.Empty(moved.RemainingDiagnostics);

        const string versionedReplaceSource = """
            using Filin;

            namespace Sample;

            [ChainedProjector(" Known ", 1)]
            public sealed class KnownProjector;
            """;

        var versioned = await ApplyInvalidNameFixAsync(
            versionedReplaceSource,
            InvalidProjectorNameCodeFixProvider.ReplaceInvalidProjectorNameEquivalenceKey,
            "Replace with projector name 'Known'");
        Assert.Contains("[ChainedProjector(\"Known\", 1)]", NormalizeNewLines(versioned.Text), StringComparison.Ordinal);
        Assert.Empty(versioned.RemainingDiagnostics);
    }

    static async Task<(string Text, ImmutableArray<Diagnostic> RemainingDiagnostics)> ApplyProjectorFixAsync(
        string source,
        string equivalenceKey,
        string expectedTitle)
    {
        source = source.Replace("//__MEMBERS__", ChainMembers, StringComparison.Ordinal);
        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var diagnosticId = source.Contains("[ChainedProjector(", StringComparison.Ordinal)
            ? DiagnosticDescriptors.MissingProjectorInterfaceId
            : DiagnosticDescriptors.MissingProjectorAttributeId;
        var diagnostics = await QueryTagTestHelper.GetDiagnosticsAsync(
            document,
            new ProjectorAttributeAnalyzer(),
            diagnosticId);
        var diagnostic = Assert.Single(diagnostics);
        var actions = await QueryTagTestHelper.GetActionsAsync(document, diagnostic, new ProjectorCodeFixProvider());
        var action = actions.Single(item =>
            (item.EquivalenceKey == equivalenceKey || item.EquivalenceKey?.StartsWith(equivalenceKey, StringComparison.Ordinal) == true) &&
            item.Title == expectedTitle);
        var changedSolution = await ApplyAsync(document, action);
        var changedDocument = changedSolution.GetDocument(document.Id)!;
        var text = (await changedDocument.GetTextAsync(TestContext.Current.CancellationToken)).ToString();
        var remaining = await QueryTagTestHelper.GetDiagnosticsAsync(
            changedDocument,
            new ProjectorAttributeAnalyzer(),
            DiagnosticDescriptors.MissingProjectorAttributeId);
        var remainingInterface = await QueryTagTestHelper.GetDiagnosticsAsync(
            changedDocument,
            new ProjectorAttributeAnalyzer(),
            DiagnosticDescriptors.MissingProjectorInterfaceId);

        return (text, [.. remaining, .. remainingInterface]);
    }

    static async Task<(string Text, ImmutableArray<Diagnostic> RemainingDiagnostics)> ApplyInvalidNameFixAsync(
        string source,
        string equivalenceKey,
        string expectedTitle)
    {
        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var diagnostic = Assert.Single(await QueryTagTestHelper.GetDiagnosticsAsync(
            document,
            new InvalidProjectorNameAnalyzer(),
            DiagnosticDescriptors.InvalidProjectorNameId));
        var actions = await QueryTagTestHelper.GetActionsAsync(document, diagnostic, new InvalidProjectorNameCodeFixProvider());
        var action = actions.Single(item => item.EquivalenceKey == equivalenceKey && item.Title == expectedTitle);
        var changedSolution = await ApplyAsync(document, action);
        var changedDocument = changedSolution.GetDocument(document.Id)!;
        var text = (await changedDocument.GetTextAsync(TestContext.Current.CancellationToken)).ToString();
        var remaining = await QueryTagTestHelper.GetDiagnosticsAsync(
            changedDocument,
            new InvalidProjectorNameAnalyzer(),
            DiagnosticDescriptors.InvalidProjectorNameId);

        return (text, remaining);
    }

    static async Task<Solution> ApplyAsync(Document document, CodeAction action)
    {
        var operations = await action.GetOperationsAsync(TestContext.Current.CancellationToken);
        return operations.OfType<ApplyChangesOperation>().Single().ChangedSolution;
    }

    static string NormalizeNewLines(string value) =>
        value.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
}
