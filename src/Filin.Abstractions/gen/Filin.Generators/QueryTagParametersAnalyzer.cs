using System.Collections.Immutable;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Filin.Generators;

/// <summary>
/// Reports <c>[QueryTagParameters]</c> values that no event type selected by the matching
/// <c>[QueryEventTypes]</c> declaration can match.
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class QueryTagParametersAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        [DiagnosticDescriptors.UnmatchedQueryTagParameter];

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
            var queryTagParametersAttribute = context.Compilation.GetTypeByMetadataName(Constants.QueryTagParametersAttribute);
            var queryEventTypesAttribute = context.Compilation.GetTypeByMetadataName(Constants.QueryEventTypesAttribute);
            var eventTypeAttribute = context.Compilation.GetTypeByMetadataName(Constants.EventTypeAttribute);
            var eventTagAttribute = context.Compilation.GetTypeByMetadataName(Constants.EventTagAttribute);

            if (queryTagParametersAttribute is null ||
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
                    queryTagParametersAttribute,
                    queryEventTypesAttribute,
                    catalog),
                SyntaxKind.Attribute);
        });
    }

    static void AnalyzeAttribute(
        SyntaxNodeAnalysisContext context,
        INamedTypeSymbol queryTagParametersAttribute,
        INamedTypeSymbol queryEventTypesAttribute,
        Lazy<EventTypeTagCatalog> catalog)
    {
        var attribute = (AttributeSyntax)context.Node;
        var semanticModel = context.SemanticModel;

        if (attribute.ArgumentList is null ||
            semanticModel.GetSymbolInfo(attribute, context.CancellationToken).Symbol is not IMethodSymbol constructor ||
            !SymbolEqualityComparer.Default.Equals(constructor.ContainingType, queryTagParametersAttribute))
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

            var tagParameter = rawValue.Trim();

            if (tagParameter.Length == 0)
            {
                continue;
            }

            if (catalog.Value.CanMatchQueryTagParameter(selection.Names, tagParameter))
            {
                continue;
            }

            context.ReportDiagnostic(Diagnostic.Create(
                DiagnosticDescriptors.UnmatchedQueryTagParameter,
                expression.GetLocation(),
                tagParameter,
                queryId,
                DiagnosticFormatting.FormatQuotedList(
                    catalog.Value.GetAvailableTagParameters(selection.Names))));
        }
    }
}
