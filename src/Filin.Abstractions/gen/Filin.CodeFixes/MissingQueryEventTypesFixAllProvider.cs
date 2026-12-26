using System.Collections.Immutable;
using System.Globalization;

using Filin.Generators;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Filin.CodeFixes;

/// <summary>
/// Applies query attribute fixes in descending source order and adds at most one
/// <c>[QueryEventTypes]</c> attribute per target type and query identifier.
/// </summary>
internal sealed class MissingQueryEventTypesFixAllProvider : FixAllProvider
{
    internal static readonly MissingQueryEventTypesFixAllProvider Instance = new();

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

        if (equivalenceKey is null || !TryParseOperation(equivalenceKey, out var operationKind, out var candidateQueryId))
        {
            return null;
        }

        var changedSolution = fixAllContext.Solution;
        var changedAnyDocument = false;
        var addedQueryEventTypes = new HashSet<string>(StringComparer.Ordinal);

        foreach (var document in GetDocuments(fixAllContext))
        {
            fixAllContext.CancellationToken.ThrowIfCancellationRequested();

            var diagnostics = (await fixAllContext.GetDocumentDiagnosticsAsync(document).ConfigureAwait(false))
                .Where(static diagnostic =>
                    string.Equals(diagnostic.Id, DiagnosticDescriptors.MissingQueryEventTypesId, StringComparison.Ordinal))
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

            var queryEventTypesAttribute = semanticModel.Compilation.GetTypeByMetadataName(Constants.QueryEventTypesAttribute);
            var pending = new List<PendingFix>();

            foreach (var diagnostic in diagnostics)
            {
                if (TryCreatePendingFix(
                        root,
                        semanticModel,
                        queryEventTypesAttribute,
                        diagnostic,
                        operationKind,
                        candidateQueryId,
                        addedQueryEventTypes,
                        out var fix))
                {
                    pending.Add(fix);
                }
            }

            var currentRoot = root;

            foreach (var fix in pending)
            {
                fixAllContext.CancellationToken.ThrowIfCancellationRequested();

                var attribute = MissingQueryEventTypesCodeFixProvider.FindTargetAttribute(
                    currentRoot,
                    fix.Diagnostic.Location.SourceSpan);

                if (attribute is null)
                {
                    continue;
                }

                SyntaxNode? updatedRoot = null;

                if (operationKind == FixAllOperationKind.Add)
                {
                    updatedRoot = MissingQueryEventTypesCodeFixProvider.AddQueryEventTypes(
                        currentRoot,
                        attribute,
                        fix.QueryId,
                        fix.QueryEventTypesAttributeName!);
                }
                else if (operationKind == FixAllOperationKind.Remove)
                {
                    if (QueryEventTypesCodeFixProvider.TryRemoveAttributeFromRoot(
                            currentRoot,
                            attribute,
                            out var removedRoot))
                    {
                        updatedRoot = removedRoot;
                    }
                }
                else
                {
                    updatedRoot = MissingQueryEventTypesCodeFixProvider.ChangeQueryId(
                        currentRoot,
                        attribute,
                        fix.QueryIdArgumentIndex,
                        fix.CandidateQueryId);
                }

                if (updatedRoot is not null)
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

        var title = operationKind == FixAllOperationKind.Add
            ? Localization.AddQueryEventTypesFixAllTitle
            : operationKind == FixAllOperationKind.Change
                ? Localization.GetChangeQueryIdFixAllTitle(candidateQueryId!.Value)
                : Localization.RemoveQueryAttributeFixAllTitle;

        return CodeAction.Create(
            title,
            _ => Task.FromResult(changedSolution),
            equivalenceKey);
    }

    static bool TryCreatePendingFix(
        SyntaxNode root,
        SemanticModel semanticModel,
        INamedTypeSymbol? queryEventTypesAttribute,
        Diagnostic diagnostic,
        FixAllOperationKind operationKind,
        int? candidateQueryId,
        HashSet<string> addedQueryEventTypes,
        out PendingFix fix)
    {
        fix = default!;

        var attribute = MissingQueryEventTypesCodeFixProvider.FindTargetAttribute(
            root,
            diagnostic.Location.SourceSpan);

        if (attribute is null ||
            attribute.Parent is not AttributeListSyntax { Parent: TypeDeclarationSyntax declaration } ||
            !MissingQueryEventTypesCodeFixProvider.TryGetQueryAttributeConstructor(
                semanticModel,
                attribute,
                CancellationToken.None,
                out var constructor) ||
            semanticModel.GetDeclaredSymbol(declaration, CancellationToken.None) is not INamedTypeSymbol targetType ||
            !QueryAttributeSyntax.TryGetQueryId(
                attribute,
                constructor,
                semanticModel,
                CancellationToken.None,
                out var queryId))
        {
            return false;
        }

        if (operationKind == FixAllOperationKind.Add)
        {
            var key = targetType.ContainingAssembly.Identity.GetDisplayName() +
                "|" +
                targetType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) +
                "|" +
                queryId.ToString(CultureInfo.InvariantCulture);

            if (!addedQueryEventTypes.Add(key))
            {
                return false;
            }

            fix = new PendingFix(
                Diagnostic: diagnostic,
                QueryId: queryId,
                CandidateQueryId: queryId,
                QueryIdArgumentIndex: null,
                QueryEventTypesAttributeName: MissingQueryEventTypesCodeFixProvider.GetQueryEventTypesAttributeName(
                    semanticModel,
                    declaration.SpanStart));

            return true;
        }

        if (operationKind == FixAllOperationKind.Remove)
        {
            fix = new PendingFix(
                Diagnostic: diagnostic,
                QueryId: queryId,
                CandidateQueryId: queryId,
                QueryIdArgumentIndex: null,
                QueryEventTypesAttributeName: null);

            return true;
        }

        if (queryEventTypesAttribute is null ||
            candidateQueryId is null ||
            !QueryEventTypeSelection.GetQueryIds(targetType, queryEventTypesAttribute).Contains(candidateQueryId.Value) ||
            !QueryAttributeSyntax.TryGetQueryIdArgument(
                attribute,
                constructor,
                semanticModel,
                CancellationToken.None,
                out var queryIdArgument,
                out _))
        {
            return false;
        }

        int? argumentIndex = queryIdArgument is null || attribute.ArgumentList is null
            ? null
            : attribute.ArgumentList.Arguments.IndexOf(queryIdArgument);

        fix = new PendingFix(
            Diagnostic: diagnostic,
            QueryId: queryId,
            CandidateQueryId: candidateQueryId.Value,
            QueryIdArgumentIndex: argumentIndex,
            QueryEventTypesAttributeName: null);

        return true;
    }

    static bool TryParseOperation(
        string equivalenceKey,
        out FixAllOperationKind operationKind,
        out int? candidateQueryId)
    {
        candidateQueryId = null;

        if (string.Equals(
                equivalenceKey,
                MissingQueryEventTypesCodeFixProvider.AddQueryEventTypesEquivalenceKey,
                StringComparison.Ordinal))
        {
            operationKind = FixAllOperationKind.Add;
            return true;
        }

        if (string.Equals(
                equivalenceKey,
                MissingQueryEventTypesCodeFixProvider.RemoveQueryAttributeEquivalenceKey,
                StringComparison.Ordinal))
        {
            operationKind = FixAllOperationKind.Remove;
            return true;
        }

        if (equivalenceKey.StartsWith(
                MissingQueryEventTypesCodeFixProvider.ChangeQueryIdEquivalenceKeyPrefix,
                StringComparison.Ordinal) &&
            int.TryParse(
                equivalenceKey.Substring(MissingQueryEventTypesCodeFixProvider.ChangeQueryIdEquivalenceKeyPrefix.Length),
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out var queryId))
        {
            operationKind = FixAllOperationKind.Change;
            candidateQueryId = queryId;
            return true;
        }

        operationKind = default;
        return false;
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

    enum FixAllOperationKind
    {
        Add,
        Change,
        Remove
    }

    sealed record PendingFix(
        Diagnostic Diagnostic,
        int QueryId,
        int CandidateQueryId,
        int? QueryIdArgumentIndex,
        string? QueryEventTypesAttributeName);
}
