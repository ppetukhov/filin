using System.Collections.Immutable;

using Filin.Generators;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;

namespace Filin.CodeFixes;

/// <summary>
/// Applies tag name fixes in descending source order so multiple values in the same
/// attribute can be fixed in one pass.
/// </summary>
internal sealed class InvalidTagNameFixAllProvider : FixAllProvider
{
    internal static readonly InvalidTagNameFixAllProvider Instance = new();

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

        var equivalenceKey = fixAllContext.CodeActionEquivalenceKey;
        var replaceAction = string.Equals(
            equivalenceKey,
            InvalidTagNameCodeFixProvider.ReplaceInvalidTagEquivalenceKey,
            StringComparison.Ordinal);
        InvalidTagTargetKind? removeKind = equivalenceKey switch
        {
            InvalidTagNameCodeFixProvider.RemoveInvalidEventTagEquivalenceKey => InvalidTagTargetKind.EventTag,
            InvalidTagNameCodeFixProvider.RemoveInvalidQueryTagEquivalenceKey => InvalidTagTargetKind.QueryTags,
            InvalidTagNameCodeFixProvider.RemoveInvalidQueryTagParameterEquivalenceKey => InvalidTagTargetKind.QueryTagParameters,
            InvalidTagNameCodeFixProvider.RemoveInvalidTagFromEquivalenceKey => InvalidTagTargetKind.From,
            _ => null,
        };

        if ((!replaceAction && removeKind is null) ||
            !fixAllContext.DiagnosticIds.Contains(DiagnosticDescriptors.InvalidTagNameId))
        {
            return null;
        }

        var changedSolution = fixAllContext.Solution;
        var changedAnyDocument = false;

        foreach (var document in GetDocuments(changedSolution, fixAllContext))
        {
            fixAllContext.CancellationToken.ThrowIfCancellationRequested();

            var diagnostics = (await fixAllContext.GetDocumentDiagnosticsAsync(document).ConfigureAwait(false))
                .Where(diagnostic => string.Equals(
                    diagnostic.Id,
                    DiagnosticDescriptors.InvalidTagNameId,
                    StringComparison.Ordinal))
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

            var operations = new List<(Diagnostic Diagnostic, InvalidTagTargetKind Kind, IMethodSymbol Constructor, string? Replacement)>();

            foreach (var diagnostic in diagnostics)
            {
                fixAllContext.CancellationToken.ThrowIfCancellationRequested();

                var targetExpression = AttributeValueCodeFixHelper.FindTargetExpression(
                    root,
                    diagnostic.Location.SourceSpan);

                if (targetExpression is null ||
                    !InvalidTagNameCodeFixProvider.TryGetTargetKind(
                        semanticModel,
                        targetExpression,
                        fixAllContext.CancellationToken,
                        out var kind,
                        out var constructor) ||
                    constructor is null)
                {
                    continue;
                }

                if (!replaceAction)
                {
                    if (removeKind == kind)
                    {
                        operations.Add((diagnostic, kind, constructor, null));
                    }

                    continue;
                }

                var constantValue = semanticModel.GetConstantValue(targetExpression, fixAllContext.CancellationToken);

                if (!constantValue.HasValue || constantValue.Value is not string rawValue)
                {
                    continue;
                }

                var sanitized = TagNameValidation.SanitizeTagName(rawValue);

                if (!TagNameValidation.IsValidTagName(sanitized) ||
                    string.Equals(sanitized, rawValue, StringComparison.Ordinal))
                {
                    continue;
                }

                operations.Add((diagnostic, kind, constructor, sanitized));
            }

            var currentRoot = root;

            foreach (var operation in operations)
            {
                fixAllContext.CancellationToken.ThrowIfCancellationRequested();

                var targetExpression = AttributeValueCodeFixHelper.FindTargetExpression(
                    currentRoot,
                    operation.Diagnostic.Location.SourceSpan);

                if (targetExpression is null)
                {
                    continue;
                }

                if (operation.Replacement is not null)
                {
                    currentRoot = InvalidTagNameCodeFixProvider.ReplaceTagInRoot(
                        currentRoot,
                        targetExpression,
                        operation.Replacement);
                    continue;
                }

                if (InvalidTagNameCodeFixProvider.TryRemoveTagInRoot(
                        currentRoot,
                        targetExpression,
                        operation.Kind,
                        operation.Constructor,
                        out var updatedRoot) &&
                    updatedRoot is not null)
                {
                    currentRoot = updatedRoot;
                }
            }

            if (!ReferenceEquals(currentRoot, root))
            {
                changedSolution = changedSolution.WithDocumentSyntaxRoot(document.Id, currentRoot);
                changedAnyDocument = true;
            }
        }

        if (!changedAnyDocument)
        {
            return null;
        }

        var title = replaceAction
            ? Localization.ReplaceInvalidTagsFixAllTitle
            : removeKind == InvalidTagTargetKind.EventTag
                ? Localization.RemoveInvalidEventTagTitle
                : removeKind == InvalidTagTargetKind.QueryTags
                    ? Localization.RemoveInvalidQueryTagTitle
                    : removeKind == InvalidTagTargetKind.QueryTagParameters
                        ? Localization.RemoveInvalidQueryTagParameterTitle
                        : Localization.RemoveInvalidTagFromTitle;

        return CodeAction.Create(
            title,
            _ => Task.FromResult(changedSolution),
            equivalenceKey);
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
