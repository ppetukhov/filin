using System.Globalization;

using Filin.CodeFixes;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;

namespace Filin.Generators.Tests;

public sealed class QueryTagParametersCodeFixTests
{
    const string Events = """
        [EventType("CourseRenamed")]
        public sealed class CourseRenamed([EventTag("course")] System.Guid CourseId);
        """;

    [Fact]
    public async Task RemoveOneValue_KeepsQueryIdOtherValueAndFrom()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(1, "CourseRenamed")]
            [QueryTagParameters(1, "course", "missing", From = "old-course")]
            public sealed class Projector;

            """ + Events;

        var result = await ApplyFixAsync(source);

        var normalized = QueryTagTestHelper.NormalizeNewLines(result.Text);
        Assert.Contains("[QueryTagParameters(1, \"course\", From = \"old-course\")]", normalized, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task RemoveLastValue_RemovesWholeAttributeAndPreservesDocumentationAndOtherAttributes()
    {
        const string source = """
            using Filin;

            namespace Sample;

            /// <summary>
            /// Handles courses.
            /// </summary>
            [System.Obsolete]
            [QueryEventTypes("CourseRenamed")]
            [QueryTagParameters(1, "missing", From = "old-course")]
            public sealed class Projector;

            """ + Events;

        var result = await ApplyFixAsync(source);

        var normalized = QueryTagTestHelper.NormalizeNewLines(result.Text);
        Assert.DoesNotContain("[QueryTagParameters", normalized, StringComparison.Ordinal);
        Assert.Contains("/// Handles courses.\n/// </summary>\n[System.Obsolete]\n[QueryEventTypes(\"CourseRenamed\")]\npublic sealed class Projector", normalized, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task RemoveArrayElement_KeepsRemainingElements()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(1, "CourseRenamed")]
            [QueryTagParameters(1, new[] { "course", "missing" })]
            public sealed class Projector;

            """ + Events;

        var result = await ApplyFixAsync(source);

        var normalized = QueryTagTestHelper.NormalizeNewLines(result.Text);
        Assert.Contains("\"course\"", normalized, StringComparison.Ordinal);
        Assert.DoesNotContain("\"missing\"", normalized, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task RemoveOnlyArrayElement_RemovesWholeAttribute()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(1, "CourseRenamed")]
            [QueryTagParameters(1, new string[] { "missing" })]
            public sealed class Projector;

            """ + Events;

        var result = await ApplyFixAsync(source);

        Assert.DoesNotContain("[QueryTagParameters", result.Text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task FixAll_RemovesMultipleInvalidValuesFromSameAttribute()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(1, "CourseRenamed")]
            [QueryTagParameters(1, "missing-one", "course", "missing-two")]
            public sealed class Projector;

            """ + Events;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);

        var result = await QueryTagTestHelper.ApplyFixAllAsync(
            document,
            new QueryTagParametersAnalyzer(),
            DiagnosticDescriptors.UnmatchedQueryTagParameterId,
            new QueryTagParametersCodeFixProvider(),
            FixAllScope.Document,
            QueryTagParametersCodeFixProvider.RemoveQueryTagParameterEquivalenceKey);

        var normalized = QueryTagTestHelper.NormalizeNewLines(result.Text);
        Assert.Contains("[QueryTagParameters(1, \"course\")]", normalized, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task FixAll_RemovesInvalidValuesAcrossDocument()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("CourseRenamed")]
            [QueryTagParameters("missing-one")]
            public sealed class FirstProjector;

            [QueryEventTypes("CourseRenamed")]
            [QueryTagParameters("missing-two")]
            public sealed class SecondProjector;

            """ + Events;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);

        var result = await QueryTagTestHelper.ApplyFixAllAsync(
            document,
            new QueryTagParametersAnalyzer(),
            DiagnosticDescriptors.UnmatchedQueryTagParameterId,
            new QueryTagParametersCodeFixProvider(),
            FixAllScope.Document,
            QueryTagParametersCodeFixProvider.RemoveQueryTagParameterEquivalenceKey);

        Assert.DoesNotContain("[QueryTagParameters", result.Text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public void FixableDiagnosticIdsAndFixAll_AreConfigured()
    {
        var provider = new QueryTagParametersCodeFixProvider();
        var analyzer = new QueryTagParametersAnalyzer();

        Assert.Equal([DiagnosticDescriptors.UnmatchedQueryTagParameterId], provider.FixableDiagnosticIds);
        Assert.Contains(analyzer.SupportedDiagnostics, static diagnostic => diagnostic.Id == DiagnosticDescriptors.UnmatchedQueryTagParameterId);
        Assert.IsType<UnmatchedQueryTagFixAllProvider>(provider.GetFixAllProvider());
        Assert.Equal(
            [FixAllScope.Document, FixAllScope.Project, FixAllScope.Solution],
            provider.GetFixAllProvider().GetSupportedFixAllScopes().ToArray());
    }

    [Theory]
    [InlineData("ru", "Удалить несоответствующий параметр тега из [QueryTagParameters]")]
    [InlineData("en", "Remove unmatched tag parameter from [QueryTagParameters]")]
    [InlineData("de", "Remove unmatched tag parameter from [QueryTagParameters]")]
    public void FixTitle_IsLocalizedWithEnglishFallback(string cultureName, string expectedTitle)
    {
        var originalCulture = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);

            Assert.Equal(expectedTitle, Localization.RemoveQueryTagParameterTitle);
        }
        finally
        {
            CultureInfo.CurrentUICulture = originalCulture;
        }
    }

    static Task<QueryTagTestHelper.FixResult> ApplyFixAsync(string source)
    {
        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);

        return QueryTagTestHelper.ApplyFixAsync(
            document,
            new QueryTagParametersAnalyzer(),
            DiagnosticDescriptors.UnmatchedQueryTagParameterId,
            new QueryTagParametersCodeFixProvider(),
            static action => action.EquivalenceKey == QueryTagParametersCodeFixProvider.RemoveQueryTagParameterEquivalenceKey);
    }
}

public sealed class QueryTagsCodeFixTests
{
    const string Events = """
        [EventType("CourseRenamed")]
        public sealed class CourseRenamed([EventTag("course")] System.Guid CourseId);
        """;

    [Fact]
    public async Task RemoveOneValue_KeepsQueryIdAndOtherValue()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(1, "CourseRenamed")]
            [QueryTags(1, "course:fixed", "missing")]
            public sealed class Projector;

            """ + Events;

        var result = await ApplyFixAsync(source);

        var normalized = QueryTagTestHelper.NormalizeNewLines(result.Text);
        Assert.Contains("[QueryTags(1, \"course:fixed\")]", normalized, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task RemoveLastValue_RemovesWholeAttributeAndPreservesOtherAttributes()
    {
        const string source = """
            using Filin;

            namespace Sample;

            /// <summary>
            /// Handles courses.
            /// </summary>
            [System.Obsolete]
            [QueryEventTypes("CourseRenamed")]
            [QueryTags("missing")]
            public sealed class Projector;

            """ + Events;

        var result = await ApplyFixAsync(source);

        var normalized = QueryTagTestHelper.NormalizeNewLines(result.Text);
        Assert.DoesNotContain("[QueryTags", normalized, StringComparison.Ordinal);
        Assert.Contains("/// Handles courses.\n/// </summary>\n[System.Obsolete]\n[QueryEventTypes(\"CourseRenamed\")]\npublic sealed class Projector", normalized, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task RemoveLastValueInSharedAttributeList_KeepsOtherAttribute()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("CourseRenamed")]
            [System.Obsolete, QueryTags("missing")]
            public sealed class Projector;

            """ + Events;

        var result = await ApplyFixAsync(source);

        var normalized = QueryTagTestHelper.NormalizeNewLines(result.Text);
        Assert.DoesNotContain("QueryTags", normalized, StringComparison.Ordinal);
        Assert.Contains("[System.Obsolete]", normalized, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task FixAll_RemovesMultipleInvalidValuesFromSameAttribute()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(1, "CourseRenamed")]
            [QueryTags(1, "missing-one", "course:fixed", "missing-two")]
            public sealed class Projector;

            """ + Events;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);

        var result = await QueryTagTestHelper.ApplyFixAllAsync(
            document,
            new QueryTagsAnalyzer(),
            DiagnosticDescriptors.UnmatchedQueryTagId,
            new QueryTagsCodeFixProvider(),
            FixAllScope.Document,
            QueryTagsCodeFixProvider.RemoveQueryTagEquivalenceKey);

        var normalized = QueryTagTestHelper.NormalizeNewLines(result.Text);
        Assert.Contains("[QueryTags(1, \"course:fixed\")]", normalized, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public void FixableDiagnosticIdsAndFixAll_AreConfigured()
    {
        var provider = new QueryTagsCodeFixProvider();
        var analyzer = new QueryTagsAnalyzer();

        Assert.Equal([DiagnosticDescriptors.UnmatchedQueryTagId], provider.FixableDiagnosticIds);
        Assert.Contains(analyzer.SupportedDiagnostics, static diagnostic => diagnostic.Id == DiagnosticDescriptors.UnmatchedQueryTagId);
        Assert.IsType<UnmatchedQueryTagFixAllProvider>(provider.GetFixAllProvider());
    }

    [Theory]
    [InlineData("ru", "Удалить несоответствующий тег из [QueryTags]")]
    [InlineData("en", "Remove unmatched tag from [QueryTags]")]
    [InlineData("de", "Remove unmatched tag from [QueryTags]")]
    public void FixTitle_IsLocalizedWithEnglishFallback(string cultureName, string expectedTitle)
    {
        var originalCulture = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);

            Assert.Equal(expectedTitle, Localization.RemoveQueryTagTitle);
        }
        finally
        {
            CultureInfo.CurrentUICulture = originalCulture;
        }
    }

    static Task<QueryTagTestHelper.FixResult> ApplyFixAsync(string source)
    {
        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);

        return QueryTagTestHelper.ApplyFixAsync(
            document,
            new QueryTagsAnalyzer(),
            DiagnosticDescriptors.UnmatchedQueryTagId,
            new QueryTagsCodeFixProvider(),
            static action => action.EquivalenceKey == QueryTagsCodeFixProvider.RemoveQueryTagEquivalenceKey);
    }
}
