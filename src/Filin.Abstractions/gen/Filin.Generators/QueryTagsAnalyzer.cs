using System.Collections.Immutable;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Filin.Generators;

/// <summary>
/// Reports <c>[QueryTags]</c> values that no event type selected by the matching
/// <c>[QueryEventTypes]</c> declaration can produce.
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class QueryTagsAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        [DiagnosticDescriptors.UnmatchedQueryTag];

    /// <inheritdoc/>
    public override void Initialize(AnalysisContext context)
    {
        if (context is null)
        {
            throw new ArgumentNullException(nameof(context));
        }

        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(static context =>
        {
            var queryTagsAttribute = context.Compilation.GetTypeByMetadataName(Constants.QueryTagsAttribute);
            var queryEventTypesAttribute = context.Compilation.GetTypeByMetadataName(Constants.QueryEventTypesAttribute);
            var eventTypeAttribute = context.Compilation.GetTypeByMetadataName(Constants.EventTypeAttribute);
            var eventTagAttribute = context.Compilation.GetTypeByMetadataName(Constants.EventTagAttribute);

            if (queryTagsAttribute is null ||
                queryEventTypesAttribute is null ||
                eventTypeAttribute is null ||
                eventTagAttribute is null)
            {
                return;
            }

            var catalog = new Lazy<EventTypeTagCatalog>(
                () => EventTypeTagCatalog.Create(context.Compilation, eventTypeAttribute, eventTagAttribute),
                LazyThreadSafetyMode.ExecutionAndPublication);

            context.RegisterSyntaxNodeAction(
                syntaxContext => AnalyzeAttribute(
                    syntaxContext,
                    queryTagsAttribute,
                    queryEventTypesAttribute,
                    catalog),
                SyntaxKind.Attribute);
        });
    }

    static void AnalyzeAttribute(
        SyntaxNodeAnalysisContext context,
        INamedTypeSymbol queryTagsAttribute,
        INamedTypeSymbol queryEventTypesAttribute,
        Lazy<EventTypeTagCatalog> catalog)
    {
        var attribute = (AttributeSyntax)context.Node;
        var semanticModel = context.SemanticModel;

        if (attribute.ArgumentList is null ||
            semanticModel.GetSymbolInfo(attribute, context.CancellationToken).Symbol is not IMethodSymbol constructor ||
            !SymbolEqualityComparer.Default.Equals(constructor.ContainingType, queryTagsAttribute))
        {
            return;
        }

        if (attribute.Parent is not AttributeListSyntax { Parent: TypeDeclarationSyntax declaration } ||
            semanticModel.GetDeclaredSymbol(declaration, context.CancellationToken) is not INamedTypeSymbol targetType)
        {
            return;
        }

        if (!QueryAttributeSyntax.TryGetQueryId(
                attribute,
                constructor,
                semanticModel,
                context.CancellationToken,
                out var queryId))
        {
            return;
        }

        var selection = QueryEventTypeSelection.Get(targetType, queryEventTypesAttribute, queryId);

        if (!selection.HasDeclaration ||
            selection.HasInvalidNames ||
            selection.AllowsAnyEventType)
        {
            return;
        }

        foreach (var expression in QueryAttributeSyntax.GetValueExpressions(attribute, constructor))
        {
            context.CancellationToken.ThrowIfCancellationRequested();

            var constantValue = semanticModel.GetConstantValue(expression, context.CancellationToken);

            if (!constantValue.HasValue || constantValue.Value is not string rawValue)
            {
                continue;
            }

            var tag = rawValue.Trim();

            if (tag.Length == 0)
            {
                continue;
            }

            if (catalog.Value.CanMatchQueryTag(selection.Names, tag))
            {
                continue;
            }

            context.ReportDiagnostic(Diagnostic.Create(
                DiagnosticDescriptors.UnmatchedQueryTag,
                expression.GetLocation(),
                tag,
                queryId,
                DiagnosticFormatting.FormatQuotedList(
                    catalog.Value.GetAvailableQueryTags(selection.Names))));
        }
    }
}
