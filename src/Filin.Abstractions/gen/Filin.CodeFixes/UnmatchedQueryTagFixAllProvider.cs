using System.Collections.Immutable;

using Filin.Generators;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Filin.CodeFixes;

/// <summary>
/// Applies unmatched query tag removals in descending source order so multiple values in the
/// same attribute can be fixed in one pass.
/// </summary>
internal sealed class UnmatchedQueryTagFixAllProvider : FixAllProvider
{
    internal static readonly UnmatchedQueryTagFixAllProvider QueryTagParameters = new(
        DiagnosticDescriptors.UnmatchedQueryTagParameterId,
        QueryTagParametersCodeFixProvider.RemoveQueryTagParameterEquivalenceKey,
        Localization.RemoveQueryTagParameterTitle);

    internal static readonly UnmatchedQueryTagFixAllProvider QueryTags = new(
        DiagnosticDescriptors.UnmatchedQueryTagId,
        QueryTagsCodeFixProvider.RemoveQueryTagEquivalenceKey,
        Localization.RemoveQueryTagTitle);

    readonly string _diagnosticId;
    readonly string _equivalenceKey;
    readonly string _title;

    UnmatchedQueryTagFixAllProvider(string diagnosticId, string equivalenceKey, string title)
    {
        _diagnosticId = diagnosticId;
        _equivalenceKey = equivalenceKey;
        _title = title;
    }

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

        if (!string.Equals(fixAllContext.CodeActionEquivalenceKey, _equivalenceKey, StringComparison.Ordinal) ||
            !fixAllContext.DiagnosticIds.Contains(_diagnosticId))
        {
            return null;
        }

        var changedSolution = fixAllContext.Solution;
        var changedAnyDocument = false;

        foreach (var document in GetDocuments(fixAllContext))
        {
            fixAllContext.CancellationToken.ThrowIfCancellationRequested();

            var diagnostics = (await fixAllContext.GetDocumentDiagnosticsAsync(document).ConfigureAwait(false))
                .Where(diagnostic => string.Equals(diagnostic.Id, _diagnosticId, StringComparison.Ordinal))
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

            var removals = new List<(Diagnostic Diagnostic, IMethodSymbol Constructor)>();

            foreach (var diagnostic in diagnostics)
            {
                var targetExpression = AttributeValueCodeFixHelper.FindTargetExpression(
                    root,
                    diagnostic.Location.SourceSpan);

                if (targetExpression?.FirstAncestorOrSelf<AttributeSyntax>() is not { } attribute ||
                    semanticModel.GetSymbolInfo(attribute, fixAllContext.CancellationToken).Symbol is not IMethodSymbol constructor)
                {
                    continue;
                }

                removals.Add((diagnostic, constructor));
            }

            var currentRoot = root;

            foreach (var (diagnostic, constructor) in removals)
            {
                fixAllContext.CancellationToken.ThrowIfCancellationRequested();

                var targetExpression = AttributeValueCodeFixHelper.FindTargetExpression(
                    currentRoot,
                    diagnostic.Location.SourceSpan);

                if (targetExpression is null)
                {
                    continue;
                }

                if (AttributeValueCodeFixHelper.TryRemoveValueFromRoot(
                    currentRoot,
                    targetExpression,
                    constructor,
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

        return CodeAction.Create(
            _title,
            _ => Task.FromResult(changedSolution),
            _equivalenceKey);
    }

    static IEnumerable<Document> GetDocuments(FixAllContext context)
    {
        if (context.Scope == FixAllScope.Document)
        {
            return context.Document is not null ? [context.Document] : [];
        }

        if (context.Scope == FixAllScope.Project)
        {
            return context.Project is not null ? context.Project.Documents : [];
        }

        return context.Solution.Projects.SelectMany(static project => project.Documents);
    }
}
