using System.Collections.Immutable;
using System.Globalization;

using Filin.CodeFixes;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;

namespace Filin.Generators.Tests;

public sealed class InvalidTagNameCodeFixTests
{
    [Theory]
    [InlineData("course:", "course")]
    [InlineData(" course: ", "course")]
    [InlineData("course\u200B", "course")]
    [InlineData("course::", "course")]
    [InlineData("course:value:", "course:value")]
    public async Task ReplaceInvalidEventTag_SanitizesValue(string rawTag, string expectedTag)
    {
        var source = $$"""
            using Filin;

            namespace Sample;

            [EventTag("{{rawTag}}")]
            public sealed class Course;
            """;

        var result = await ApplyFixAsync(
            source,
            InvalidTagNameCodeFixProvider.ReplaceInvalidTagEquivalenceKey);

        Assert.Contains($"[EventTag(\"{expectedTag}\")]", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task ReplaceInvalidEventTagOnRecordParameter_PreservesParameter()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            public sealed record Course([EventTag("course:")] Guid Id);
            """;

        var result = await ApplyFixAsync(
            source,
            InvalidTagNameCodeFixProvider.ReplaceInvalidTagEquivalenceKey);

        Assert.Contains("[EventTag(\"course\")] Guid Id", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task RemoveInvalidEventTag_RemovesOnlyAttributeAndPreservesOtherAttributesAndDocumentation()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            /// <summary>
            /// A course.
            /// </summary>
            [Obsolete]
            [EventTag(":")]
            public sealed class Course;
            """;

        var result = await ApplyFixAsync(
            source,
            InvalidTagNameCodeFixProvider.RemoveInvalidEventTagEquivalenceKey);

        var text = NormalizeNewLines(result.Text);
        Assert.DoesNotContain("[EventTag", text, StringComparison.Ordinal);
        Assert.Contains("/// A course.\n/// </summary>\n[Obsolete]\npublic sealed class Course", text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task RemoveInvalidEventTagOnRecordParameter_RemovesOnlyAttribute()
    {
        const string source = """
            using System;
            using Filin;

            namespace Sample;

            public sealed record Course([EventTag(":")] Guid Id);
            """;

        var result = await ApplyFixAsync(
            source,
            InvalidTagNameCodeFixProvider.RemoveInvalidEventTagEquivalenceKey);

        Assert.DoesNotContain("[EventTag", result.Text, StringComparison.Ordinal);
        Assert.Contains("Guid Id", result.Text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task EmptyEventTag_OffersOnlyRemoveAction()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventTag("")]
            public sealed class Course;
            """;

        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);
        var diagnostic = Assert.Single(await GetDiagnosticsAsync(document));
        var actions = await QueryTagTestHelper.GetActionsAsync(
            document,
            diagnostic,
            new InvalidTagNameCodeFixProvider());

        var action = Assert.Single(actions);
        Assert.Equal(InvalidTagNameCodeFixProvider.RemoveInvalidEventTagEquivalenceKey, action.EquivalenceKey);
    }

    [Fact]
    public async Task ReplaceInvalidQueryTag_SanitizesTrailingColon()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryTags("course:")]
            public sealed class Projector;
            """;

        var result = await ApplyFixAsync(
            source,
            InvalidTagNameCodeFixProvider.ReplaceInvalidTagEquivalenceKey);

        Assert.Contains("[QueryTags(\"course\")]", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task RemoveOneInvalidQueryTag_KeepsQueryIdAndOtherValue()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryTags(1, "course:42", "course:")]
            public sealed class Projector;
            """;

        var result = await ApplyFixAsync(
            source,
            InvalidTagNameCodeFixProvider.RemoveInvalidQueryTagEquivalenceKey);

        Assert.Contains("[QueryTags(1, \"course:42\")]", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task RemoveLastInvalidQueryTag_RemovesWholeAttribute()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryTags("course:")]
            public sealed class Projector;
            """;

        var result = await ApplyFixAsync(
            source,
            InvalidTagNameCodeFixProvider.RemoveInvalidQueryTagEquivalenceKey);

        Assert.DoesNotContain("[QueryTags", result.Text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task ReplaceInvalidQueryTagParameter_SanitizesTrailingColon()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryTagParameters("course:")]
            public sealed class Projector;
            """;

        var result = await ApplyFixAsync(
            source,
            InvalidTagNameCodeFixProvider.ReplaceInvalidTagEquivalenceKey);

        Assert.Contains("[QueryTagParameters(\"course\")]", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task RemoveOneInvalidQueryTagParameter_KeepsQueryIdAndOtherValue()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryTagParameters(1, "course", "student:")]
            public sealed class Projector;
            """;

        var result = await ApplyFixAsync(
            source,
            InvalidTagNameCodeFixProvider.RemoveInvalidQueryTagParameterEquivalenceKey);

        Assert.Contains("[QueryTagParameters(1, \"course\")]", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task RemoveLastInvalidQueryTagParameter_RemovesWholeAttribute()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryTagParameters("course:")]
            public sealed class Projector;
            """;

        var result = await ApplyFixAsync(
            source,
            InvalidTagNameCodeFixProvider.RemoveInvalidQueryTagParameterEquivalenceKey);

        Assert.DoesNotContain("[QueryTagParameters", result.Text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task ReplaceInvalidFrom_SanitizesTrailingColonAndKeepsOtherArguments()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryTagParameters(1, "student", From = "new-student:")]
            public sealed class Projector;
            """;

        var result = await ApplyFixAsync(
            source,
            InvalidTagNameCodeFixProvider.ReplaceInvalidTagEquivalenceKey);

        Assert.Contains("[QueryTagParameters(1, \"student\", From = \"new-student\")]", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task RemoveInvalidFrom_RemovesOnlyNamedArgument()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryTagParameters(1, "student", From = ":")]
            public sealed class Projector;
            """;

        var result = await ApplyFixAsync(
            source,
            InvalidTagNameCodeFixProvider.RemoveInvalidTagFromEquivalenceKey);

        Assert.Contains("[QueryTagParameters(1, \"student\")]", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task FixAll_ReplacesInvalidTagsAcrossAttributesAndFrom()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventTag("course:")]
            public sealed class Course;

            [QueryTags("course:42", "student:")]
            public sealed class Projector;

            [QueryTagParameters("student:", From = "new-student:")]
            public sealed class StudentProjector;
            """;

        var result = await ApplyFixAllAsync(
            source,
            FixAllScope.Document,
            InvalidTagNameCodeFixProvider.ReplaceInvalidTagEquivalenceKey);

        var text = NormalizeNewLines(result.Text);
        Assert.Contains("[EventTag(\"course\")]", text, StringComparison.Ordinal);
        Assert.Contains("[QueryTags(\"course:42\", \"student\")]", text, StringComparison.Ordinal);
        Assert.Contains("[QueryTagParameters(\"student\", From = \"new-student\")]", text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public async Task FixAll_RemovesMultipleInvalidQueryTagParametersFromSameAttribute()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryTagParameters(1, "course:", "student", "missing:")]
            public sealed class Projector;
            """;

        var result = await ApplyFixAllAsync(
            source,
            FixAllScope.Document,
            InvalidTagNameCodeFixProvider.RemoveInvalidQueryTagParameterEquivalenceKey);

        Assert.Contains("[QueryTagParameters(1, \"student\")]", NormalizeNewLines(result.Text), StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Theory]
    [InlineData(FixAllScope.Document)]
    [InlineData(FixAllScope.Project)]
    [InlineData(FixAllScope.Solution)]
    public async Task FixAll_ReplacesInvalidTagsInSelectedScope(FixAllScope scope)
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventTag("course:")]
            public sealed class Course;

            [QueryTags("student:")]
            public sealed class Projector;
            """;

        var result = await ApplyFixAllAsync(
            source,
            scope,
            InvalidTagNameCodeFixProvider.ReplaceInvalidTagEquivalenceKey);

        var text = NormalizeNewLines(result.Text);
        Assert.Contains("[EventTag(\"course\")]", text, StringComparison.Ordinal);
        Assert.Contains("[QueryTags(\"student\")]", text, StringComparison.Ordinal);
        Assert.Empty(result.RemainingDiagnostics);
    }

    [Fact]
    public void FixableDiagnosticIdsAndFixAll_AreConfigured()
    {
        var provider = new InvalidTagNameCodeFixProvider();
        var analyzer = new InvalidTagNameAnalyzer();

        Assert.Equal([DiagnosticDescriptors.InvalidTagNameId], provider.FixableDiagnosticIds);
        Assert.Contains(analyzer.SupportedDiagnostics, static diagnostic => diagnostic.Id == DiagnosticDescriptors.InvalidTagNameId);
        Assert.IsType<InvalidTagNameFixAllProvider>(provider.GetFixAllProvider());
        Assert.Equal(
            [FixAllScope.Document, FixAllScope.Project, FixAllScope.Solution],
            provider.GetFixAllProvider().GetSupportedFixAllScopes().ToArray());
    }

    [Theory]
    [InlineData("ru", "Заменить на тег 'course'", "Удалить атрибут [EventTag]", "Удалить некорректный тег из [QueryTags]", "Удалить некорректный параметр тега из [QueryTagParameters]", "Удалить аргумент From из [QueryTagParameters]", "Заменить некорректные теги очищенными именами")]
    [InlineData("en", "Replace with tag 'course'", "Remove [EventTag] attribute", "Remove invalid tag from [QueryTags]", "Remove invalid tag parameter from [QueryTagParameters]", "Remove From argument from [QueryTagParameters]", "Replace invalid tags with sanitized names")]
    [InlineData("de", "Replace with tag 'course'", "Remove [EventTag] attribute", "Remove invalid tag from [QueryTags]", "Remove invalid tag parameter from [QueryTagParameters]", "Remove From argument from [QueryTagParameters]", "Replace invalid tags with sanitized names")]
    public void FixTitles_AreLocalizedWithEnglishFallback(
        string cultureName,
        string expectedReplaceTitle,
        string expectedRemoveEventTagTitle,
        string expectedRemoveQueryTagTitle,
        string expectedRemoveQueryTagParameterTitle,
        string expectedRemoveFromTitle,
        string expectedFixAllTitle)
    {
        var originalCulture = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);

            Assert.Equal(expectedReplaceTitle, Localization.GetReplaceInvalidTagTitle("course"));
            Assert.Equal(expectedRemoveEventTagTitle, Localization.RemoveInvalidEventTagTitle);
            Assert.Equal(expectedRemoveQueryTagTitle, Localization.RemoveInvalidQueryTagTitle);
            Assert.Equal(expectedRemoveQueryTagParameterTitle, Localization.RemoveInvalidQueryTagParameterTitle);
            Assert.Equal(expectedRemoveFromTitle, Localization.RemoveInvalidTagFromTitle);
            Assert.Equal(expectedFixAllTitle, Localization.ReplaceInvalidTagsFixAllTitle);
        }
        finally
        {
            CultureInfo.CurrentUICulture = originalCulture;
        }
    }

    static string NormalizeNewLines(string text) => text.Replace("\r\n", "\n", StringComparison.Ordinal);

    static async Task<QueryTagTestHelper.FixResult> ApplyFixAsync(string source, string equivalenceKey)
    {
        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);

        return await QueryTagTestHelper.ApplyFixAsync(
            document,
            new InvalidTagNameAnalyzer(),
            DiagnosticDescriptors.InvalidTagNameId,
            new InvalidTagNameCodeFixProvider(),
            action => action.EquivalenceKey == equivalenceKey);
    }

    static async Task<QueryTagTestHelper.FixResult> ApplyFixAllAsync(
        string source,
        FixAllScope scope,
        string equivalenceKey)
    {
        using var workspace = new AdhocWorkspace();
        var document = QueryTagTestHelper.CreateDocument(workspace, source);

        return await QueryTagTestHelper.ApplyFixAllAsync(
            document,
            new InvalidTagNameAnalyzer(),
            DiagnosticDescriptors.InvalidTagNameId,
            new InvalidTagNameCodeFixProvider(),
            scope,
            equivalenceKey);
    }

    static async Task<ImmutableArray<Diagnostic>> GetDiagnosticsAsync(Document document) =>
        await QueryTagTestHelper.GetDiagnosticsAsync(
            document,
            new InvalidTagNameAnalyzer(),
            DiagnosticDescriptors.InvalidTagNameId);
}
