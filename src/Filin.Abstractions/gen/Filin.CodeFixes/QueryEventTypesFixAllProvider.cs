using System.Collections.Immutable;

using Filin.Generators;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Formatting;

namespace Filin.CodeFixes;

/// <summary>
/// Applies event type contract fixes in descending source order so multiple values in the same
/// attribute can be fixed in one pass.
/// </summary>
internal sealed class QueryEventTypesFixAllProvider : FixAllProvider
{
    internal static readonly QueryEventTypesFixAllProvider Instance = new();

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
        var removeQueryEventTypeAction = string.Equals(
            equivalenceKey,
            QueryEventTypesCodeFixProvider.RemoveQueryEventTypeEquivalenceKey,
            StringComparison.Ordinal);
        var removeEventTypeAttributeAction = string.Equals(
            equivalenceKey,
            InvalidEventTypeNameCodeFixProvider.RemoveEventTypeAttributeEquivalenceKey,
            StringComparison.Ordinal);
        var removeAction = removeQueryEventTypeAction || removeEventTypeAttributeAction;
        string? replacement = null;

        if (!removeAction)
        {
            if (equivalenceKey is null ||
                !equivalenceKey.StartsWith(QueryEventTypesCodeFixProvider.ReplaceQueryEventTypeEquivalenceKeyPrefix, StringComparison.Ordinal))
            {
                return null;
            }

            replacement = equivalenceKey.Substring(QueryEventTypesCodeFixProvider.ReplaceQueryEventTypeEquivalenceKeyPrefix.Length);
        }

        var solution = fixAllContext.Solution;
        var changedSolution = solution;
        var changedAnyDocument = false;

        foreach (var document in GetDocuments(solution, fixAllContext))
        {
            fixAllContext.CancellationToken.ThrowIfCancellationRequested();

            var diagnostics = (await fixAllContext.GetDocumentDiagnosticsAsync(document).ConfigureAwait(false))
                .Where(diagnostic =>
                    fixAllContext.DiagnosticIds.Contains(diagnostic.Id) &&
                    diagnostic.Id is DiagnosticDescriptors.UnknownQueryEventTypeId or DiagnosticDescriptors.InvalidEventTypeNameId)
                .OrderByDescending(static diagnostic => diagnostic.Location.SourceSpan.Start)
                .ToImmutableArray();

            if (diagnostics.IsDefaultOrEmpty)
            {
                continue;
            }

            var root = await document.GetSyntaxRootAsync(fixAllContext.CancellationToken).ConfigureAwait(false);

            if (root is null)
            {
                continue;
            }

            var semanticModel = removeQueryEventTypeAction
                ? await document.GetSemanticModelAsync(fixAllContext.CancellationToken).ConfigureAwait(false)
                : null;
            var removals = new List<(Diagnostic Diagnostic, IMethodSymbol? Constructor)>();

            foreach (var diagnostic in diagnostics)
            {
                IMethodSymbol? constructor = null;

                if (removeQueryEventTypeAction)
                {
                    var originalTarget = QueryEventTypesCodeFixProvider.FindTargetExpression(
                        root,
                        diagnostic.Location.SourceSpan);

                    if (semanticModel is null ||
                        originalTarget is null ||
                        !TryGetConstructor(semanticModel, originalTarget, fixAllContext.CancellationToken, out constructor))
                    {
                        continue;
                    }
                }

                removals.Add((diagnostic, constructor));
            }

            var currentRoot = root;

            foreach (var (diagnostic, constructor) in removals)
            {
                fixAllContext.CancellationToken.ThrowIfCancellationRequested();

                var targetExpression = QueryEventTypesCodeFixProvider.FindTargetExpression(
                    currentRoot,
                    diagnostic.Location.SourceSpan);

                if (targetExpression is null)
                {
                    continue;
                }

                if (removeEventTypeAttributeAction)
                {
                    if (targetExpression.FirstAncestorOrSelf<AttributeSyntax>() is { } attribute &&
                        QueryEventTypesCodeFixProvider.TryRemoveAttributeFromRoot(
                            currentRoot,
                            attribute,
                            out var updatedRoot) &&
                        updatedRoot is not null)
                    {
                        currentRoot = updatedRoot;
                    }
                }
                else if (removeQueryEventTypeAction)
                {
                    if (constructor is null)
                    {
                        continue;
                    }

                    if (QueryEventTypesCodeFixProvider.TryRemoveEventTypeFromRoot(
                        currentRoot,
                        targetExpression,
                        constructor,
                        out var updatedRoot) &&
                        updatedRoot is not null)
                    {
                        currentRoot = updatedRoot;
                    }
                }
                else if (replacement is not null)
                {
                    var literalExpression = SyntaxFactory
                        .LiteralExpression(SyntaxKind.StringLiteralExpression, SyntaxFactory.Literal(replacement))
                        .WithTriviaFrom(targetExpression)
                        .WithAdditionalAnnotations(Formatter.Annotation);
                    currentRoot = currentRoot.ReplaceNode(targetExpression, literalExpression);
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

        var title = removeQueryEventTypeAction
            ? Localization.RemoveQueryEventTypeTitle
            : removeEventTypeAttributeAction
                ? Localization.RemoveEventTypeAttributeTitle
                : Localization.GetReplaceQueryEventTypeTitle(replacement!);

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

    static bool TryGetConstructor(
        SemanticModel semanticModel,
        ExpressionSyntax targetExpression,
        CancellationToken cancellationToken,
        out IMethodSymbol constructor)
    {
        constructor = null!;

        if (targetExpression.FirstAncestorOrSelf<AttributeSyntax>() is not { } attribute ||
            semanticModel.GetSymbolInfo(attribute, cancellationToken).Symbol is not IMethodSymbol method)
        {
            return false;
        }

        constructor = method;

        return true;
    }
}
