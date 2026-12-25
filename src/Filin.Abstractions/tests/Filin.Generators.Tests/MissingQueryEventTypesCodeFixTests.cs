using System.Globalization;

using Filin.CodeFixes;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;

namespace Filin.Generators.Tests;

public sealed class MissingQueryEventTypesCodeFixTests
{
    [Fact]
    public async Task AddEmptyQueryEventTypes_KeepsQueryTags()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryTags(1, "course")]
            public sealed class Projector;
            """;

        var result = await ApplyFixAsync(source, MissingQueryEventTypesCodeFixProvider.AddQueryEventTypesEquivalenceKey);
        var normalized = QueryTagTestHelper.NormalizeNewLines(result.Text);

        Assert.Contains("[QueryTags(1, \"course\")]", normalized, StringComparison.Ordinal);
        Assert.Contains("[QueryEventTypes(1)]", normalized, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task AddEmptyQueryEventTypes_UsesDefaultQueryIdAndKeepsFrom()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryTagParameters("course", From = "old-course")]
            public sealed class Projector;
            """;

        var result = await ApplyFixAsync(source, MissingQueryEventTypesCodeFixProvider.AddQueryEventTypesEquivalenceKey);
        var normalized = QueryTagTestHelper.NormalizeNewLines(result.Text);

        Assert.Contains("[QueryTagParameters(\"course\", From = \"old-course\")]", normalized, StringComparison.Ordinal);
        Assert.Contains("[QueryEventTypes(0)]", normalized, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task ChangeQueryId_ReplacesExplicitArgument()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(2)]
            [QueryTags(1, "course")]
            public sealed class Projector;
            """;

        var result = await ApplyFixAsync(
            source,
            MissingQueryEventTypesCodeFixProvider.ChangeQueryIdEquivalenceKeyPrefix + "2");
        var normalized = QueryTagTestHelper.NormalizeNewLines(result.Text);

        Assert.Contains("[QueryTags(2, \"course\")]", normalized, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task ChangeQueryId_InsertsArgumentWhenQueryIdWasOmitted()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(2)]
            [QueryTags("course")]
            public sealed class Projector;
            """;

        var result = await ApplyFixAsync(
            source,
            MissingQueryEventTypesCodeFixProvider.ChangeQueryIdEquivalenceKeyPrefix + "2");
        var normalized = QueryTagTestHelper.NormalizeNewLines(result.Text);

        Assert.Contains("[QueryTags(2, \"course\")]", normalized, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task RemoveQueryAttribute_PreservesDocumentationAndOtherAttributes()
    {
        const string source = """
            using Filin;

            namespace Sample;

            /// <summary>
            /// Handles courses.
            /// </summary>
            [System.Obsolete]
            [QueryTags(1, "course")]
            public sealed class Projector;
            """;

        var result = await ApplyFixAsync(source, MissingQueryEventTypesCodeFixProvider.RemoveQueryAttributeEquivalenceKey);
        var normalized = QueryTagTestHelper.NormalizeNewLines(result.Text);

        Assert.DoesNotContain("[QueryTags", normalized, StringComparison.Ordinal);
        Assert.Contains("/// <summary>\n/// Handles courses.\n/// </summary>\n[System.Obsolete]\npublic sealed class Projector", normalized, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task FixAll_AddsOnlyOneQueryEventTypesForSameTypeAndQueryId()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryTags(1, "course")]
            [QueryTagParameters(1, "course")]
            public sealed class Projector;
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);

        var result = await QueryTagTestHelper.ApplyFixAllAsync(
            document,
            new MissingQueryEventTypesAnalyzer(),
            DiagnosticDescriptors.MissingQueryEventTypesId,
            new MissingQueryEventTypesCodeFixProvider(),
            FixAllScope.Document,
            MissingQueryEventTypesCodeFixProvider.AddQueryEventTypesEquivalenceKey);
        var normalized = QueryTagTestHelper.NormalizeNewLines(result.Text);

        Assert.Equal(1, CountOccurrences(normalized, "[QueryEventTypes(1)]"));
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task FixAll_ChangeQueryIdOnlyAppliesWhereCandidateExists()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(2)]
            [QueryTags(1, "first")]
            public sealed class FirstProjector;

            [QueryEventTypes(3)]
            [QueryTags(1, "second")]
            public sealed class SecondProjector;
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);

        var result = await QueryTagTestHelper.ApplyFixAllAsync(
            document,
            new MissingQueryEventTypesAnalyzer(),
            DiagnosticDescriptors.MissingQueryEventTypesId,
            new MissingQueryEventTypesCodeFixProvider(),
            FixAllScope.Document,
            MissingQueryEventTypesCodeFixProvider.ChangeQueryIdEquivalenceKeyPrefix + "2");
        var normalized = QueryTagTestHelper.NormalizeNewLines(result.Text);

        Assert.Contains("[QueryTags(2, \"first\")]", normalized, StringComparison.Ordinal);
        Assert.Contains("[QueryTags(1, \"second\")]", normalized, StringComparison.Ordinal);
        Assert.Single(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task FixAll_RemoveRemovesAllQueryAttributes()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryTags(1, "first")]
            public sealed class FirstProjector;

            [QueryTagParameters(2, "second")]
            public sealed class SecondProjector;
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);

        var result = await QueryTagTestHelper.ApplyFixAllAsync(
            document,
            new MissingQueryEventTypesAnalyzer(),
            DiagnosticDescriptors.MissingQueryEventTypesId,
            new MissingQueryEventTypesCodeFixProvider(),
            FixAllScope.Document,
            MissingQueryEventTypesCodeFixProvider.RemoveQueryAttributeEquivalenceKey);

        Assert.DoesNotContain("[QueryTags", result.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("[QueryTagParameters", result.Text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public void FixableDiagnosticIdsAndFixAll_AreConfigured()
    {
        var provider = new MissingQueryEventTypesCodeFixProvider();
        var analyzer = new MissingQueryEventTypesAnalyzer();

        Assert.Equal([DiagnosticDescriptors.MissingQueryEventTypesId], provider.FixableDiagnosticIds);
        Assert.Contains(analyzer.SupportedDiagnostics, static diagnostic => diagnostic.Id == DiagnosticDescriptors.MissingQueryEventTypesId);
        Assert.IsType<MissingQueryEventTypesFixAllProvider>(provider.GetFixAllProvider());
        Assert.Equal(
            [FixAllScope.Document, FixAllScope.Project, FixAllScope.Solution],
            provider.GetFixAllProvider().GetSupportedFixAllScopes().ToArray());
    }

    [Theory]
    [InlineData("ru", "Добавить [QueryEventTypes(1)], чтобы разрешить любой тип события", "Использовать существующий queryId 2", "Удалить [QueryTags]")]
    [InlineData("en", "Add [QueryEventTypes(1)] to allow any event type", "Use existing query id 2", "Remove [QueryTags]")]
    [InlineData("de", "Add [QueryEventTypes(1)] to allow any event type", "Use existing query id 2", "Remove [QueryTags]")]
    public void FixTitles_AreLocalizedWithEnglishFallback(
        string cultureName,
        string expectedAddTitle,
        string expectedChangeTitle,
        string expectedRemoveTitle)
    {
        var originalCulture = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);

            Assert.Equal(expectedAddTitle, Localization.GetAddQueryEventTypesTitle(1));
            Assert.Equal(expectedChangeTitle, Localization.GetChangeQueryIdTitle(2));
            Assert.Equal(expectedRemoveTitle, Localization.GetRemoveQueryAttributeTitle("QueryTags"));
        }
        finally
        {
            CultureInfo.CurrentUICulture = originalCulture;
        }
    }

    static Task<QueryTagTestHelper.FixResult> ApplyFixAsync(string source, string equivalenceKey)
    {
        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);

        return QueryTagTestHelper.ApplyFixAsync(
            document,
            new MissingQueryEventTypesAnalyzer(),
            DiagnosticDescriptors.MissingQueryEventTypesId,
            new MissingQueryEventTypesCodeFixProvider(),
            action => action.EquivalenceKey == equivalenceKey);
    }

    static int CountOccurrences(string text, string value)
    {
        var count = 0;
        var index = 0;

        while ((index = text.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += value.Length;
        }

        return count;
    }
}
