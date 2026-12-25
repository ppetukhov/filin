using System.Collections.Immutable;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Filin.Generators;

/// <summary>
/// Reports <c>[QueryTags]</c> and <c>[QueryTagParameters]</c> attributes that have no
/// <c>[QueryEventTypes]</c> declaration with the same query identifier.
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class MissingQueryEventTypesAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        [DiagnosticDescriptors.MissingQueryEventTypes];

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
            var queryTagParametersAttribute = context.Compilation.GetTypeByMetadataName(Constants.QueryTagParametersAttribute);
            var queryEventTypesAttribute = context.Compilation.GetTypeByMetadataName(Constants.QueryEventTypesAttribute);

            if (queryTagsAttribute is null ||
                queryTagParametersAttribute is null ||
                queryEventTypesAttribute is null)
            {
                return;
            }

            context.RegisterSyntaxNodeAction(
                syntaxContext => AnalyzeAttribute(
                    syntaxContext,
                    queryTagsAttribute,
                    queryTagParametersAttribute,
                    queryEventTypesAttribute),
                SyntaxKind.Attribute);
        });
    }

    static void AnalyzeAttribute(
        SyntaxNodeAnalysisContext context,
        INamedTypeSymbol queryTagsAttribute,
        INamedTypeSymbol queryTagParametersAttribute,
        INamedTypeSymbol queryEventTypesAttribute)
    {
        var attribute = (AttributeSyntax)context.Node;
        var semanticModel = context.SemanticModel;

        if (semanticModel.GetSymbolInfo(attribute, context.CancellationToken).Symbol is not IMethodSymbol constructor)
        {
            return;
        }

        var attributeClass = constructor.ContainingType;

        if (!SymbolEqualityComparer.Default.Equals(attributeClass, queryTagsAttribute) &&
            !SymbolEqualityComparer.Default.Equals(attributeClass, queryTagParametersAttribute))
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

        if (selection.HasDeclaration)
        {
            return;
        }

        var attributeName = attributeClass.Name.EndsWith("Attribute", StringComparison.Ordinal)
            ? attributeClass.Name.Substring(0, attributeClass.Name.Length - "Attribute".Length)
            : attributeClass.Name;
        var existingQueryIds = QueryEventTypeSelection.GetQueryIds(targetType, queryEventTypesAttribute);
        var additionalLocations = ImmutableArray.CreateBuilder<Location>();

        foreach (var candidate in targetType.GetAttributes())
        {
            if (!SymbolEqualityComparer.Default.Equals(candidate.AttributeClass, queryEventTypesAttribute))
            {
                continue;
            }

            var candidateSyntax = candidate.ApplicationSyntaxReference?.GetSyntax(context.CancellationToken);

            if (candidateSyntax is not null)
            {
                additionalLocations.Add(candidateSyntax.GetLocation());
            }
        }

        context.ReportDiagnostic(Diagnostic.Create(
            DiagnosticDescriptors.MissingQueryEventTypes,
            attribute.GetLocation(),
            additionalLocations.ToImmutable(),
            properties: null,
            "[" + attributeName + "]",
            queryId,
            targetType.ToDisplayString(),
            DiagnosticFormatting.FormatNumberList(existingQueryIds)));
    }
}
