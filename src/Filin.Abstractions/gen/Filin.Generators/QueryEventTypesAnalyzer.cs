using System.Collections.Immutable;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Filin.Generators;

/// <summary>
/// Reports <c>[QueryEventTypes]</c> values that do not match an event declared with <c>[EventType]</c>,
/// including its version.
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class QueryEventTypesAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        [DiagnosticDescriptors.UnknownQueryEventType, DiagnosticDescriptors.InvalidEventTypeName];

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
            var queryEventTypesAttribute = context.Compilation.GetTypeByMetadataName(Constants.QueryEventTypesAttribute);
            var eventTypeAttribute = context.Compilation.GetTypeByMetadataName(Constants.EventTypeAttribute);

            if (queryEventTypesAttribute is null || eventTypeAttribute is null)
            {
                return;
            }

            var catalog = new Lazy<EventTypeCatalog>(
                () => EventTypeCatalog.Create(context.Compilation, eventTypeAttribute),
                LazyThreadSafetyMode.ExecutionAndPublication);

            context.RegisterSyntaxNodeAction(
                syntaxContext => AnalyzeAttribute(syntaxContext, queryEventTypesAttribute, catalog),
                SyntaxKind.Attribute);
        });
    }

    static void AnalyzeAttribute(
        SyntaxNodeAnalysisContext context,
        INamedTypeSymbol queryEventTypesAttribute,
        Lazy<EventTypeCatalog> catalog)
    {
        var attribute = (AttributeSyntax)context.Node;
        var semanticModel = context.SemanticModel;

        if (attribute.ArgumentList is null ||
            semanticModel.GetSymbolInfo(attribute, context.CancellationToken).Symbol is not IMethodSymbol constructor ||
            !SymbolEqualityComparer.Default.Equals(constructor.ContainingType, queryEventTypesAttribute))
        {
            return;
        }

        var eventTypeCatalog = catalog.Value;
        var arguments = attribute.ArgumentList.Arguments;

        for (var index = 0; index < arguments.Count; index++)
        {
            var argument = arguments[index];
            var parameter = QueryEventTypesSyntax.GetParameter(constructor, index, argument);

            if (parameter is null || parameter.Type.SpecialType == SpecialType.System_Int32)
            {
                continue;
            }

            foreach (var expression in QueryEventTypesSyntax.GetEventTypeExpressions(argument.Expression))
            {
                context.CancellationToken.ThrowIfCancellationRequested();

                var constantValue = semanticModel.GetConstantValue(expression, context.CancellationToken);

                if (!constantValue.HasValue)
                {
                    continue;
                }

                if (constantValue.Value is null)
                {
                    context.ReportDiagnostic(Diagnostic.Create(
                        DiagnosticDescriptors.InvalidEventTypeName,
                        expression.GetLocation(),
                        string.Empty));

                    continue;
                }

                if (constantValue.Value is not string rawValue)
                {
                    continue;
                }

                if (!EventTypeNameValidation.IsValidName(rawValue))
                {
                    context.ReportDiagnostic(Diagnostic.Create(
                        DiagnosticDescriptors.InvalidEventTypeName,
                        expression.GetLocation(),
                        rawValue));

                    continue;
                }

                if (eventTypeCatalog.Contains(rawValue))
                {
                    continue;
                }

                var suggestions = eventTypeCatalog.FindSuggestions(rawValue);
                var additionalLocations = DiagnosticFormatting.Locations(
                    suggestions.Select(static suggestion => suggestion.Location));

                context.ReportDiagnostic(Diagnostic.Create(
                    DiagnosticDescriptors.UnknownQueryEventType,
                    expression.GetLocation(),
                    additionalLocations,
                    properties: null,
                    rawValue,
                    DiagnosticFormatting.FormatQuotedList(
                        suggestions.Select(static suggestion => suggestion.CanonicalName))));
            }
        }
    }

}
