using System.Collections.Immutable;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Filin.Generators;

/// <summary>
/// Reports types implementing <c>Filin.IProjector&lt;TState&gt;</c> that have no
/// <c>[QueryEventTypes]</c> attribute.
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class MissingProjectorQueryEventTypesAnalyzer : DiagnosticAnalyzer
{
    const string IProjectorMetadataName = "Filin.IProjector`1";
    const string IChainedProjectorMetadataName = "Filin.IChainedProjector`1";

    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        [DiagnosticDescriptors.MissingProjectorQueryEventTypes];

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
            var projectorType = context.Compilation.GetTypeByMetadataName(IProjectorMetadataName);
            var chainedProjectorType = context.Compilation.GetTypeByMetadataName(IChainedProjectorMetadataName);
            var queryEventTypesAttribute = context.Compilation.GetTypeByMetadataName(Constants.QueryEventTypesAttribute);
            var queryTagsAttribute = context.Compilation.GetTypeByMetadataName(Constants.QueryTagsAttribute);
            var queryTagParametersAttribute = context.Compilation.GetTypeByMetadataName(Constants.QueryTagParametersAttribute);

            if (projectorType is null || queryEventTypesAttribute is null)
            {
                return;
            }

            context.RegisterSymbolAction(
                symbolContext => AnalyzeSymbol(
                    symbolContext,
                    projectorType,
                    chainedProjectorType,
                    queryEventTypesAttribute,
                    queryTagsAttribute,
                    queryTagParametersAttribute),
                SymbolKind.NamedType);
        });
    }

    static void AnalyzeSymbol(
        SymbolAnalysisContext context,
        INamedTypeSymbol projectorType,
        INamedTypeSymbol? chainedProjectorType,
        INamedTypeSymbol queryEventTypesAttribute,
        INamedTypeSymbol? queryTagsAttribute,
        INamedTypeSymbol? queryTagParametersAttribute)
    {
        if (context.Symbol is not INamedTypeSymbol symbol ||
            symbol.TypeKind is not (TypeKind.Class or TypeKind.Struct))
        {
            return;
        }

        if (!ImplementsProjector(symbol, projectorType) ||
            (chainedProjectorType is not null && ImplementsProjector(symbol, chainedProjectorType)) ||
            HasAttribute(symbol, queryEventTypesAttribute) ||
            HasNonDefaultQueryIdAttribute(symbol, queryTagsAttribute, queryTagParametersAttribute))
        {
            return;
        }

        var location = symbol.Locations.FirstOrDefault(static x => x.IsInSource);

        if (location is null)
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            DiagnosticDescriptors.MissingProjectorQueryEventTypes,
            location,
            symbol.ToDisplayString()));
    }

    static bool ImplementsProjector(INamedTypeSymbol symbol, INamedTypeSymbol projectorType)
    {
        if (SymbolEqualityComparer.Default.Equals(symbol.OriginalDefinition, projectorType))
        {
            return true;
        }

        foreach (var implementedInterface in symbol.Interfaces)
        {
            if (ImplementsProjector(implementedInterface, projectorType))
            {
                return true;
            }
        }

        return false;
    }

    static bool HasAttribute(INamedTypeSymbol symbol, INamedTypeSymbol attributeType)
    {
        foreach (var attribute in symbol.GetAttributes())
        {
            if (SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, attributeType))
            {
                return true;
            }
        }

        return false;
    }

    static bool HasNonDefaultQueryIdAttribute(
        INamedTypeSymbol symbol,
        INamedTypeSymbol? queryTagsAttribute,
        INamedTypeSymbol? queryTagParametersAttribute)
    {
        foreach (var attribute in symbol.GetAttributes())
        {
            if (!SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, queryTagsAttribute) &&
                !SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, queryTagParametersAttribute))
            {
                continue;
            }

            if (attribute.ConstructorArguments.Length > 0 &&
                attribute.ConstructorArguments[0].Kind == TypedConstantKind.Primitive &&
                attribute.ConstructorArguments[0].Value is int queryId &&
                queryId != 0)
            {
                return true;
            }
        }

        return false;
    }
}
