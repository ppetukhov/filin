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
        var moveVersionAction = string.Equals(
            equivalenceKey,
            InvalidEventTypeNameCodeFixProvider.MoveEventTypeVersionToArgumentEquivalenceKey,
            StringComparison.Ordinal);
        var removeAction = removeQueryEventTypeAction || removeEventTypeAttributeAction;
        string? replacement = null;

        if (!removeAction && !moveVersionAction)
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

            var semanticModel = await document.GetSemanticModelAsync(fixAllContext.CancellationToken).ConfigureAwait(false);

            if (semanticModel is null)
            {
                continue;
            }

            var compilation = semanticModel.Compilation;
            var eventTypeAttribute = compilation.GetTypeByMetadataName(Constants.EventTypeAttribute);
            var queryEventTypesAttribute = compilation.GetTypeByMetadataName(Constants.QueryEventTypesAttribute);
            EventTypeCatalog? catalog = null;
            EventTypeCatalog GetCatalog() =>
                catalog ??= eventTypeAttribute is null
                    ? throw new InvalidOperationException("The event type attribute is not available.")
                    : EventTypeCatalog.Create(compilation, eventTypeAttribute);

            var removals = new List<(Diagnostic Diagnostic, IMethodSymbol? Constructor)>();
            var replacements = new List<Diagnostic>();
            var versionMoves = new List<(Diagnostic Diagnostic, string BaseName, uint Version)>();

            foreach (var diagnostic in diagnostics)
            {
                var originalTarget = QueryEventTypesCodeFixProvider.FindTargetExpression(
                    root,
                    diagnostic.Location.SourceSpan);

                if (originalTarget is null ||
                    originalTarget.FirstAncestorOrSelf<AttributeSyntax>() is null)
                {
                    continue;
                }

                if (removeAction)
                {
                    if (removeEventTypeAttributeAction)
                    {
                        removals.Add((diagnostic, null));
                        continue;
                    }

                    if (TryGetConstructor(semanticModel, originalTarget, fixAllContext.CancellationToken, out var removeConstructor))
                    {
                        removals.Add((diagnostic, removeConstructor));
                    }

                    continue;
                }

                if (!TryGetConstructor(semanticModel, originalTarget, fixAllContext.CancellationToken, out var constructor))
                {
                    continue;
                }

                if (moveVersionAction)
                {
                    if (eventTypeAttribute is null ||
                        !SymbolEqualityComparer.Default.Equals(constructor.ContainingType, eventTypeAttribute) ||
                        EventTypeAttributeSyntax.HasVersionParameter(constructor))
                    {
                        continue;
                    }

                    var constantValue = semanticModel.GetConstantValue(originalTarget, fixAllContext.CancellationToken);

                    if (!constantValue.HasValue || constantValue.Value is not string rawName)
                    {
                        continue;
                    }

                    var sanitized = EventTypeNameValidation.SanitizeEventTypeName(rawName);

                    if (!EventTypeNameValidation.TryParseVersionSuffix(sanitized, out var baseName, out _, out var version) ||
                        !EventTypeNameValidation.IsValidName(baseName))
                    {
                        continue;
                    }

                    versionMoves.Add((diagnostic, baseName, version));
                    continue;
                }

                if (replacement is null)
                {
                    continue;
                }

                var isUnknownQueryEvent = string.Equals(
                    diagnostic.Id,
                    DiagnosticDescriptors.UnknownQueryEventTypeId,
                    StringComparison.Ordinal);

                if (eventTypeAttribute is not null &&
                    SymbolEqualityComparer.Default.Equals(constructor.ContainingType, eventTypeAttribute))
                {
                    if (!isUnknownQueryEvent &&
                        EventTypeNameValidation.IsValidEventTypeName(
                            replacement,
                            EventTypeAttributeSyntax.HasVersionParameter(constructor)))
                    {
                        replacements.Add(diagnostic);
                    }

                    continue;
                }

                if (queryEventTypesAttribute is not null &&
                    SymbolEqualityComparer.Default.Equals(constructor.ContainingType, queryEventTypesAttribute) &&
                    EventTypeNameValidation.IsValidName(replacement) &&
                    (!isUnknownQueryEvent ||
                        (eventTypeAttribute is not null && GetCatalog().Contains(replacement))))
                {
                    replacements.Add(diagnostic);
                }
            }

            var currentRoot = root;

            if (removeAction)
            {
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
                    else if (constructor is not null)
                    {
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
                }
            }
            else if (moveVersionAction)
            {
                foreach (var (diagnostic, baseName, version) in versionMoves)
                {
                    fixAllContext.CancellationToken.ThrowIfCancellationRequested();

                    var targetExpression = QueryEventTypesCodeFixProvider.FindTargetExpression(
                        currentRoot,
                        diagnostic.Location.SourceSpan);

                    if (targetExpression is not null &&
                        InvalidEventTypeNameCodeFixProvider.TryMoveVersionToArgument(
                            currentRoot,
                            targetExpression,
                            baseName,
                            version,
                            out var updatedRoot) &&
                        updatedRoot is not null)
                    {
                        currentRoot = updatedRoot;
                    }
                }
            }
            else if (replacement is not null)
            {
                foreach (var diagnostic in replacements)
                {
                    fixAllContext.CancellationToken.ThrowIfCancellationRequested();

                    var targetExpression = QueryEventTypesCodeFixProvider.FindTargetExpression(
                        currentRoot,
                        diagnostic.Location.SourceSpan);

                    if (targetExpression is null)
                    {
                        continue;
                    }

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
                : moveVersionAction
                    ? Localization.MoveEventTypeVersionToArgumentTitle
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
