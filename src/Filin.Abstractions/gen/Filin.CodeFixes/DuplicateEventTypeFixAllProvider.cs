using System.Collections.Immutable;

using Filin.Generators;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;

namespace Filin.CodeFixes;

/// <summary>
/// Applies duplicate event type version fixes so every fixed declaration receives a unique version.
/// </summary>
internal sealed class DuplicateEventTypeFixAllProvider : FixAllProvider
{
    internal static readonly DuplicateEventTypeFixAllProvider Instance = new();

    /// <inheritdoc/>
    public override IEnumerable<FixAllScope> GetSupportedFixAllScopes() =>
        [FixAllScope.Document, FixAllScope.Project, FixAllScope.Solution];

    /// <inheritdoc/>
    public override async Task<CodeAction?> GetFixAsync(FixAllContext fixAllContext)
    {
        if (fixAllContext is null)
        {
            throw new ArgumentNullException(nameof(fixAllContext));
        }

        if (!string.Equals(
                fixAllContext.CodeActionEquivalenceKey,
                DuplicateEventTypeCodeFixProvider.IncreaseEventTypeVersionEquivalenceKey,
                StringComparison.Ordinal))
        {
            return null;
        }

        var solution = fixAllContext.Solution;
        var changedSolution = solution;
        var changedAnyDocument = false;

        foreach (var projectGroup in GetDocuments(solution, fixAllContext).GroupBy(static document => document.Project.Id))
        {
            fixAllContext.CancellationToken.ThrowIfCancellationRequested();

            var project = solution.GetProject(projectGroup.Key);

            if (project is null)
            {
                continue;
            }

            var compilation = await project.GetCompilationAsync(fixAllContext.CancellationToken).ConfigureAwait(false);
            var eventTypeAttribute = compilation?.GetTypeByMetadataName(Constants.EventTypeAttribute);

            if (compilation is null || eventTypeAttribute is null)
            {
                continue;
            }

            var catalog = EventTypeDuplicateCatalog.Create(compilation, eventTypeAttribute);
            var reservedVersionsByBaseName = new Dictionary<string, HashSet<uint>>(StringComparer.Ordinal);

            foreach (var document in projectGroup)
            {
                fixAllContext.CancellationToken.ThrowIfCancellationRequested();

                var diagnostics = (await fixAllContext.GetDocumentDiagnosticsAsync(document).ConfigureAwait(false))
                    .Where(static diagnostic => diagnostic.Id == DiagnosticDescriptors.DuplicateEventTypeId)
                    .OrderByDescending(static diagnostic => diagnostic.Location.SourceSpan.Start)
                    .ToImmutableArray();

                if (diagnostics.IsDefaultOrEmpty)
                {
                    continue;
                }

                var root = await document.GetSyntaxRootAsync(fixAllContext.CancellationToken).ConfigureAwait(false);
                var semanticModel = await document.GetSemanticModelAsync(fixAllContext.CancellationToken).ConfigureAwait(false);

                if (root is null || semanticModel is null)
                {
                    continue;
                }

                var currentRoot = root;

                foreach (var diagnostic in diagnostics)
                {
                    fixAllContext.CancellationToken.ThrowIfCancellationRequested();

                    var originalAttribute = DuplicateEventTypeCodeFixProvider.FindAttribute(root, diagnostic.Location.SourceSpan);

                    if (originalAttribute is null ||
                        !EventTypeAttributeSyntax.TryGetDeclaration(
                            semanticModel,
                            originalAttribute,
                            eventTypeAttribute,
                            fixAllContext.CancellationToken,
                            out var declaration) ||
                        !EventTypeNameValidation.IsValidEventTypeName(declaration.Name, declaration.VersionSpecified))
                    {
                        continue;
                    }

                    if (!reservedVersionsByBaseName.TryGetValue(declaration.Name, out var reservedVersions))
                    {
                        reservedVersions = [];
                        reservedVersionsByBaseName.Add(declaration.Name, reservedVersions);
                    }

                    if (catalog.FindNextVersion(declaration.Name, declaration.Version, reservedVersions) is not { } nextVersion)
                    {
                        continue;
                    }

                    var targetAttribute = DuplicateEventTypeCodeFixProvider.FindAttribute(
                        currentRoot,
                        diagnostic.Location.SourceSpan);

                    if (targetAttribute is null ||
                        !DuplicateEventTypeCodeFixProvider.TryApplyVersion(
                            currentRoot,
                            targetAttribute,
                            declaration.Constructor,
                            nextVersion,
                            out var updatedRoot) ||
                        updatedRoot is null)
                    {
                        continue;
                    }

                    reservedVersions.Add(nextVersion);
                    currentRoot = updatedRoot;
                }

                if (!ReferenceEquals(currentRoot, root))
                {
                    changedSolution = changedSolution.WithDocumentSyntaxRoot(document.Id, currentRoot);
                    changedAnyDocument = true;
                }
            }
        }

        if (!changedAnyDocument)
        {
            return null;
        }

        return CodeAction.Create(
            Localization.IncreaseEventTypeVersionsFixAllTitle,
            _ => Task.FromResult(changedSolution),
            DuplicateEventTypeCodeFixProvider.IncreaseEventTypeVersionEquivalenceKey);
    }

    static IEnumerable<Document> GetDocuments(Solution solution, FixAllContext context)
    {
        if (context.Scope == FixAllScope.Document)
        {
            return context.Document is not null ? [context.Document] : [];
        }

        if (context.Scope == FixAllScope.Project)
        {
            return context.Project is not null ? context.Project.Documents : [];
        }

        return solution.Projects.SelectMany(static project => project.Documents);
    }
}
