using System.Collections.Immutable;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Filin.Generators;

/// <summary>
/// Reports invalid tag names in <c>[EventTag]</c>, <c>[QueryTags]</c>, and
/// <c>[QueryTagParameters]</c> attributes.
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class InvalidTagNameAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        [DiagnosticDescriptors.InvalidTagName];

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
            var eventTagAttribute = context.Compilation.GetTypeByMetadataName(Constants.EventTagAttribute);
            var queryTagsAttribute = context.Compilation.GetTypeByMetadataName(Constants.QueryTagsAttribute);
            var queryTagParametersAttribute = context.Compilation.GetTypeByMetadataName(Constants.QueryTagParametersAttribute);

            if (eventTagAttribute is null &&
                queryTagsAttribute is null &&
                queryTagParametersAttribute is null)
            {
                return;
            }

            context.RegisterSyntaxNodeAction(
                syntaxContext => AnalyzeAttribute(
                    syntaxContext,
                    eventTagAttribute,
                    queryTagsAttribute,
                    queryTagParametersAttribute),
                SyntaxKind.Attribute);
        });
    }

    static void AnalyzeAttribute(
        SyntaxNodeAnalysisContext context,
        INamedTypeSymbol? eventTagAttribute,
        INamedTypeSymbol? queryTagsAttribute,
        INamedTypeSymbol? queryTagParametersAttribute)
    {
        var attribute = (AttributeSyntax)context.Node;
        var semanticModel = context.SemanticModel;

        if (attribute.ArgumentList is null ||
            semanticModel.GetSymbolInfo(attribute, context.CancellationToken).Symbol is not IMethodSymbol constructor)
        {
            return;
        }

        var attributeType = constructor.ContainingType;
        var isEventTag = eventTagAttribute is not null &&
            SymbolEqualityComparer.Default.Equals(attributeType, eventTagAttribute);
        var isQueryTags = queryTagsAttribute is not null &&
            SymbolEqualityComparer.Default.Equals(attributeType, queryTagsAttribute);
        var isQueryTagParameters = queryTagParametersAttribute is not null &&
            SymbolEqualityComparer.Default.Equals(attributeType, queryTagParametersAttribute);

        if (!isEventTag && !isQueryTags && !isQueryTagParameters)
        {
            return;
        }

        foreach (var expression in QueryAttributeSyntax.GetValueExpressions(attribute, constructor))
        {
            AnalyzeExpression(context, semanticModel, expression);
        }

        if (!isQueryTagParameters)
        {
            return;
        }

        foreach (var argument in attribute.ArgumentList.Arguments)
        {
            if (argument.NameEquals is null ||
                !string.Equals(argument.NameEquals.Name.Identifier.ValueText, "From", StringComparison.Ordinal))
            {
                continue;
            }

            AnalyzeExpression(context, semanticModel, argument.Expression);
        }
    }

    static void AnalyzeExpression(
        SyntaxNodeAnalysisContext context,
        SemanticModel semanticModel,
        ExpressionSyntax expression)
    {
        context.CancellationToken.ThrowIfCancellationRequested();

        var constantValue = semanticModel.GetConstantValue(expression, context.CancellationToken);

        if (!constantValue.HasValue)
        {
            return;
        }

        if (constantValue.Value is null)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                DiagnosticDescriptors.InvalidTagName,
                expression.GetLocation(),
                string.Empty));

            return;
        }

        if (constantValue.Value is not string rawValue ||
            TagNameValidation.IsValidTagName(rawValue))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            DiagnosticDescriptors.InvalidTagName,
            expression.GetLocation(),
            rawValue));
    }
}
