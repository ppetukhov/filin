using System.Collections.Immutable;
using System.Globalization;

using Filin.CodeFixes;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Filin.Generators.Tests;

public sealed class ChainAnalyzerTests
{
    const string ChainMembers = """
        public static ProjectorId ProjectorId => new("LoanStateProjector");
        public static bool InMemoryOnly => true;
        public static ProjectionId GetProjectionId(Tags tags) => throw new NotImplementedException();
        public static DcbQuery GetQuery(Tags tags) => throw new NotImplementedException();
        public static LoanState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
        public static LoanState Project(DcbEventSequenced domainEvent, LoanState state) => throw new NotImplementedException();
        """;

    const string CopyProjectorMembers = """
        public static ProjectorId ProjectorId => new("CopyLoanStateProjector");
        public static bool InMemoryOnly => false;
        public static ProjectionId GetProjectionId(Tags tags) => throw new NotImplementedException();
        public static DcbQuery GetQuery(Tags tags) => throw new NotImplementedException();
        public static CopyLoanState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
        public static CopyLoanState Project(DcbEventSequenced domainEvent, CopyLoanState state) => throw new NotImplementedException();
        """;

    const string MemberProjectorMembers = """
        public static ProjectorId ProjectorId => new("MemberStatusStateProjector");
        public static bool InMemoryOnly => false;
        public static ProjectionId GetProjectionId(Tags tags) => throw new NotImplementedException();
        public static DcbQuery GetQuery(Tags tags) => throw new NotImplementedException();
        public static MemberStatusState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
        public static MemberStatusState Project(DcbEventSequenced domainEvent, MemberStatusState state) => throw new NotImplementedException();
        """;

    const string BookProjectorMembers = """
        public static ProjectorId ProjectorId => new("ReserveBookStateProjector");
        public static bool InMemoryOnly => false;
        public static ProjectionId GetProjectionId(Tags tags) => throw new NotImplementedException();
        public static DcbQuery GetQuery(Tags tags) => throw new NotImplementedException();
        public static ReserveBookState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
        public static ReserveBookState Project(DcbEventSequenced domainEvent, ReserveBookState state) => throw new NotImplementedException();
        """;

    const string ChainSource = """
        using System;
        using Filin;

        namespace Sample;

        [EventType("CopyLent")]
        public sealed class CopyLentEvent;

        [EventType("MemberSuspended")]
        public sealed class MemberSuspendedEvent;

        [EventType("BookReserved")]
        public sealed class BookReservedEvent;

        public sealed record CopyLoanState
        {
            public string? BorrowerId { get; init; }
            public string? BookId { get; init; }
        }

        public sealed record MemberStatusState
        {
            public bool IsSuspended { get; init; }
        }

        public sealed record ReserveBookState
        {
            public bool HasReservations { get; init; }
        }

        public sealed record LoanState
        {
            public CopyLoanState? Copy { get; init; }
            public MemberStatusState? Member { get; init; }
            public ReserveBookState? Book { get; init; }
        }

        [Projector("CopyLoanStateProjector")]
        [QueryEventTypes("CopyLent")]
        [QueryTagParameters("copy")]
        public sealed class CopyLoanStateProjector : IProjector<CopyLoanState>
        {
        //__COPY_MEMBERS__
        }

        [Projector("MemberStatusStateProjector")]
        [QueryEventTypes("MemberSuspended")]
        [QueryTagParameters("member")]
        public sealed class MemberStatusStateProjector : IProjector<MemberStatusState>
        {
        //__MEMBER_MEMBERS__
        }

        [Projector("ReserveBookStateProjector")]
        [QueryEventTypes("BookReserved")]
        [QueryTagParameters("book")]
        public sealed class ReserveBookStateProjector : IProjector<ReserveBookState>
        {
        //__BOOK_MEMBERS__
        }

        [ChainedProjector("LoanStateProjector")]
        [ChainStage(1, typeof(CopyLoanStateProjector), nameof(LoanState.Copy))]
        [ChainStageTag(1, "copy")]
        [ChainStage(2, typeof(MemberStatusStateProjector), nameof(LoanState.Member))]
        [ChainStageTag(2, "member", FromStage = 1, FromState = nameof(CopyLoanState.BorrowerId))]
        [ChainStage(3, typeof(ReserveBookStateProjector), nameof(LoanState.Book))]
        [ChainStageTag(3, "book", FromStage = 1, FromState = nameof(CopyLoanState.BookId))]
        public sealed class LoanStateProjector : IChainedProjector<LoanState>
        {
        //__CHAIN_MEMBERS__
        }

        public sealed partial record RenewLoan(
            [EventTag("copy")] string CopyId) : ICommand<LoanState>;
        """;

    [Fact]
    public async Task ValidChainAndStageProjectors_PassContractAndProjectorQueryAnalyzers()
    {
        var source = BuildChainSource();

        Assert.Empty(await AnalyzeAsync(source, new ProjectorAttributeAnalyzer(), DiagnosticDescriptors.MissingProjectorAttributeId));
        Assert.Empty(await AnalyzeAsync(source, new ProjectorAttributeAnalyzer(), DiagnosticDescriptors.MissingProjectorInterfaceId));
        Assert.Empty(await AnalyzeAsync(source, new MissingProjectorQueryEventTypesAnalyzer(), DiagnosticDescriptors.MissingProjectorQueryEventTypesId));
        Assert.Empty(await AnalyzeAsync(source, new InvalidProjectorNameAnalyzer(), DiagnosticDescriptors.InvalidProjectorNameId));
        Assert.Empty(await AnalyzeAsync(source, new UnusedCommandQueryEventTagAnalyzer(), DiagnosticDescriptors.UnusedCommandQueryEventTagId));
    }

    [Fact]
    public async Task ChainCommandWithOnlyCopyTag_PassesFil501()
    {
        var source = BuildChainSource();

        Assert.Empty(await AnalyzeAsync(source, new UnusedCommandQueryEventTagAnalyzer(), DiagnosticDescriptors.UnusedCommandQueryEventTagId));
    }

    [Fact]
    public async Task ChainCommandWithDerivedMemberTag_ReportsFil501()
    {
        var source = BuildChainSource().Replace(
            """
            public sealed partial record RenewLoan(
                [EventTag("copy")] string CopyId) : ICommand<LoanState>;
            """,
            """
            public sealed partial record RenewLoan(
                [EventTag("copy")] string CopyId,
                [EventTag("member")] string MemberId) : ICommand<LoanState>;
            """,
            StringComparison.Ordinal);

        var diagnostic = Assert.Single(await AnalyzeAsync(source, new UnusedCommandQueryEventTagAnalyzer(), DiagnosticDescriptors.UnusedCommandQueryEventTagId));

        Assert.Equal(DiagnosticDescriptors.UnusedCommandQueryEventTagId, diagnostic.Id);
        Assert.Contains("\"member\"", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.Contains("Sample.LoanStateProjector", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.Contains("'copy'", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ChainCommandSourcedTagWithFromRemap_ConsumesRemappedCommandTag()
    {
        var source = BuildChainSource()
            .Replace("""[ChainStageTag(1, "copy")]""", """[ChainStageTag(1, "copy", From = "copy-id")]""", StringComparison.Ordinal)
            .Replace("""[EventTag("copy")] string CopyId""", """[EventTag("copy-id")] string CopyId""", StringComparison.Ordinal);

        Assert.Empty(await AnalyzeAsync(source, new UnusedCommandQueryEventTagAnalyzer(), DiagnosticDescriptors.UnusedCommandQueryEventTagId));
    }

    [Fact]
    public async Task ChainDescriptorMissingChainedProjectorAttribute_ReportsFil203()
    {
        var source = BuildChainSource().Replace(
            """[ChainedProjector("LoanStateProjector")]""",
            string.Empty,
            StringComparison.Ordinal);

        var diagnostic = Assert.Single(await AnalyzeAsync(source, new ProjectorAttributeAnalyzer(), DiagnosticDescriptors.MissingProjectorAttributeId));

        Assert.Equal(DiagnosticDescriptors.MissingProjectorAttributeId, diagnostic.Id);
        var message = diagnostic.GetMessage(CultureInfo.InvariantCulture);
        Assert.Contains("Sample.LoanStateProjector", message, StringComparison.Ordinal);
        Assert.Contains("Filin.IChainedProjector<TState>", message, StringComparison.Ordinal);
        Assert.Contains("[ChainedProjector]", message, StringComparison.Ordinal);
        Assert.Equal(LineOf(source, "public sealed class LoanStateProjector"), diagnostic.Location.GetLineSpan().StartLinePosition.Line);
    }

    [Fact]
    public async Task TypeWithChainedProjectorButWithoutInterface_ReportsFil204AtAttribute()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [ChainedProjector("Broken")]
            public sealed class BrokenProjector;
            """;

        var diagnostic = Assert.Single(await AnalyzeAsync(source, new ProjectorAttributeAnalyzer(), DiagnosticDescriptors.MissingProjectorInterfaceId));

        Assert.Equal(DiagnosticDescriptors.MissingProjectorInterfaceId, diagnostic.Id);
        var message = diagnostic.GetMessage(CultureInfo.InvariantCulture);
        Assert.Contains("Sample.BrokenProjector", message, StringComparison.Ordinal);
        Assert.Contains("[ChainedProjector]", message, StringComparison.Ordinal);
        Assert.Contains("Filin.IChainedProjector<TState>", message, StringComparison.Ordinal);
        Assert.Equal(LineOf(source, "[ChainedProjector(\"Broken\")]"), diagnostic.Location.GetLineSpan().StartLinePosition.Line);
    }

    [Fact]
    public async Task ChainDescriptorWithProjectorAttributeOnly_ReportsFil203ForChainedAttribute()
    {
        var source = BuildChainSource().Replace(
            """[ChainedProjector("LoanStateProjector")]""",
            """[Projector("LoanStateProjector", InMemoryOnly = true)]""",
            StringComparison.Ordinal);

        var diagnostic = Assert.Single(await AnalyzeAsync(source, new ProjectorAttributeAnalyzer(), DiagnosticDescriptors.MissingProjectorAttributeId));

        Assert.Equal(DiagnosticDescriptors.MissingProjectorAttributeId, diagnostic.Id);
        Assert.Contains("[ChainedProjector]", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ChainDescriptorWithoutQueryEventTypes_DoesNotReportFil404_ButStageProjectorStillDoes()
    {
        var source = BuildChainSource()
            .Replace(
                """
                [Projector("CopyLoanStateProjector")]
                [QueryEventTypes("CopyLent")]
                [QueryTagParameters("copy")]
                """,
                """
                [Projector("CopyLoanStateProjector")]
                """,
                StringComparison.Ordinal);

        var diagnostics = await AnalyzeAsync(source, new MissingProjectorQueryEventTypesAnalyzer(), DiagnosticDescriptors.MissingProjectorQueryEventTypesId);

        var diagnostic = Assert.Single(diagnostics);
        Assert.Contains("Sample.CopyLoanStateProjector", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.DoesNotContain("Sample.LoanStateProjector", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ChainedProjectorNameValidation_ReportsFil205()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [ChainedProjector("Bad@1")]
            public sealed class BrokenProjector;
            """;

        var diagnostic = Assert.Single(await AnalyzeAsync(source, new InvalidProjectorNameAnalyzer(), DiagnosticDescriptors.InvalidProjectorNameId));

        Assert.Equal(DiagnosticDescriptors.InvalidProjectorNameId, diagnostic.Id);
        Assert.Contains("Bad@1", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.Equal(LineOf(source, "[ChainedProjector(\"Bad@1\")]"), diagnostic.Location.GetLineSpan().StartLinePosition.Line);
    }

    [Fact]
    public async Task CrossProjectCommand_IsConsumedByCommandSourcedChainStageTag()
    {
        const string contractSource = """
            using Filin;

            namespace Contracts;

            public sealed record LoanState;

            public sealed partial record RenewLoan(
                [EventTag("copy")] string CopyId) : ICommand<LoanState>;
            """;
        var contractRun = GeneratorHarness.Run(contractSource, assemblyName: "Contracts");
        Assert.Empty(contractRun.CompilationErrors);
        using var contractStream = new MemoryStream();
        var contractEmit = contractRun.OutputCompilation.Emit(contractStream, cancellationToken: TestContext.Current.CancellationToken);
        Assert.True(contractEmit.Success, string.Join(Environment.NewLine, contractEmit.Diagnostics));
        var reference = MetadataReference.CreateFromImage(contractStream.ToArray());
        const string source = """
            using System;
            using Contracts;
            using Filin;

            namespace Sample;

            [ChainedProjector("LoanStateProjector")]
            [ChainStage(1, typeof(CopyProjector), "Copy")]
            [ChainStageTag(1, "copy")]
            public sealed class LoanStateProjector : IChainedProjector<LoanState>
            {
                public static ProjectorId ProjectorId => new("LoanStateProjector");
                public static bool InMemoryOnly => true;
                public static ProjectionId GetProjectionId(Tags tags) => throw new NotImplementedException();
                public static DcbQuery GetQuery(Tags tags) => throw new NotImplementedException();
                public static LoanState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
                public static LoanState Project(DcbEventSequenced domainEvent, LoanState state) => throw new NotImplementedException();
            }

            public sealed class CopyProjector;
            """;

        var diagnostics = await QueryTagTestHelper.AnalyzeAsync(
            source,
            new UnusedCommandQueryEventTagAnalyzer(),
            DiagnosticDescriptors.UnusedCommandQueryEventTagId,
            [reference]);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public void ChainCodeFix_TitlesAreLocalizedWithEnglishFallback()
    {
        var originalCulture = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en");

            Assert.Equal("Add [ChainedProjector] attribute", Localization.AddChainedProjectorAttributeTitle);
            Assert.Equal("Remove [ChainedProjector] attribute", Localization.RemoveChainedProjectorAttributeTitle);
            Assert.Equal("Implement IChainedProjector<CourseState>", Localization.GetImplementChainedProjectorInterfaceTitle("CourseState"));
            Assert.Equal("Remove [ChainedProjector] attribute", Localization.RemoveInvalidChainedProjectorAttributeTitle);
            Assert.Equal("Move version to the [ChainedProjector] argument", Localization.MoveProjectorVersionToChainedArgumentTitle);

            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("ru");

            Assert.Equal("Добавить атрибут [ChainedProjector]", Localization.AddChainedProjectorAttributeTitle);
            Assert.Equal("Удалить атрибут [ChainedProjector]", Localization.RemoveChainedProjectorAttributeTitle);
            Assert.Equal("Реализовать IChainedProjector<CourseState>", Localization.GetImplementChainedProjectorInterfaceTitle("CourseState"));
            Assert.Equal("Удалить атрибут [ChainedProjector]", Localization.RemoveInvalidChainedProjectorAttributeTitle);
            Assert.Equal("Перенести версию в аргумент [ChainedProjector]", Localization.MoveProjectorVersionToChainedArgumentTitle);

            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("de");

            Assert.Equal("Add [ChainedProjector] attribute", Localization.AddChainedProjectorAttributeTitle);
        }
        finally
        {
            CultureInfo.CurrentUICulture = originalCulture;
        }
    }

    static int LineOf(string source, string marker)
    {
        var index = source.IndexOf(marker, StringComparison.Ordinal);
        Assert.True(index >= 0, "Marker not found: " + marker);
        var line = 0;

        for (var i = 0; i < index; i++)
        {
            if (source[i] == '\n')
            {
                line++;
            }
        }

        return line;
    }

    static string BuildChainSource() =>
        ChainSource
            .Replace("//__COPY_MEMBERS__", CopyProjectorMembers, StringComparison.Ordinal)
            .Replace("//__MEMBER_MEMBERS__", MemberProjectorMembers, StringComparison.Ordinal)
            .Replace("//__BOOK_MEMBERS__", BookProjectorMembers, StringComparison.Ordinal)
            .Replace("//__CHAIN_MEMBERS__", ChainMembers, StringComparison.Ordinal);

    static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(
        string source,
        DiagnosticAnalyzer analyzer,
        string? diagnosticId = null)
    {
        var compilation = GeneratorHarness.CreateCompilation(source);

        if (source.Contains("partial record RenewLoan", StringComparison.Ordinal))
        {
            const string generatedGetTags = """
                // <auto-generated/>
                using Filin;

                namespace Sample;

                public sealed partial record RenewLoan
                {
                    [global::System.CodeDom.Compiler.GeneratedCodeAttribute("Filin.Generators", "1.0")]
                    public Tags GetTags() => default;
                }
                """;
            compilation = compilation.AddSyntaxTrees(
                Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(
                    generatedGetTags,
                    new Microsoft.CodeAnalysis.CSharp.CSharpParseOptions(Microsoft.CodeAnalysis.CSharp.LanguageVersion.Preview),
                    path: "Generated.g.cs"));
        }

        Assert.Empty(compilation.GetDiagnostics().Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));

        var diagnostics = await compilation
            .WithAnalyzers([analyzer])
            .GetAnalyzerDiagnosticsAsync();

        return diagnosticId is null
            ? diagnostics
            : [.. diagnostics.Where(diagnostic => string.Equals(diagnostic.Id, diagnosticId, StringComparison.Ordinal))];
    }
}
