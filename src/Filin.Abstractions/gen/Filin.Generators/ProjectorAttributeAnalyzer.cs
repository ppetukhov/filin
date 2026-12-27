using System.Collections.Immutable;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Filin.Generators;

/// <summary>
/// Reports mismatches between types implementing <c>Filin.IProjector&lt;TState&gt;</c> or
/// <c>Filin.IChainedProjector&lt;TState&gt;</c> and the presence of the matching discovery attribute.
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class ProjectorAttributeAnalyzer : DiagnosticAnalyzer
{
    const string IProjectorMetadataName = "Filin.IProjector`1";
    const string IChainedProjectorMetadataName = "Filin.IChainedProjector`1";
    const string ProjectorAttributeMetadataName = "Filin.ProjectorAttribute";
    const string ChainedProjectorAttributeMetadataName = "Filin.ChainedProjectorAttribute";

    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        [DiagnosticDescriptors.MissingProjectorAttribute, DiagnosticDescriptors.MissingProjectorInterface];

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
            var projectorAttribute = context.Compilation.GetTypeByMetadataName(ProjectorAttributeMetadataName);
            var chainedProjectorAttribute = context.Compilation.GetTypeByMetadataName(ChainedProjectorAttributeMetadataName);

            if (projectorType is null && chainedProjectorType is null)
            {
                return;
            }

            context.RegisterSymbolAction(
                symbolContext => AnalyzeSymbol(
                    symbolContext,
                    projectorType,
                    chainedProjectorType,
                    projectorAttribute,
                    chainedProjectorAttribute),
                SymbolKind.NamedType);
        });
    }

    static void AnalyzeSymbol(
        SymbolAnalysisContext context,
        INamedTypeSymbol? projectorType,
        INamedTypeSymbol? chainedProjectorType,
        INamedTypeSymbol? projectorAttribute,
        INamedTypeSymbol? chainedProjectorAttribute)
    {
        if (context.Symbol is not INamedTypeSymbol symbol ||
            symbol.TypeKind is not (TypeKind.Class or TypeKind.Struct))
        {
            return;
        }

        var implementsChainedProjector = chainedProjectorType is not null && ImplementsInterface(symbol, chainedProjectorType);
        var implementsProjector = projectorType is not null && ImplementsInterface(symbol, projectorType);
        var projectorAttributeData = projectorAttribute is null ? null : FindAttribute(symbol, projectorAttribute);
        var chainedAttributeData = chainedProjectorAttribute is null ? null : FindAttribute(symbol, chainedProjectorAttribute);

        if (implementsChainedProjector)
        {
            if (chainedAttributeData is null)
            {
                ReportMissingAttribute(
                    context,
                    symbol,
                    "Filin.IChainedProjector<TState>",
                    "[ChainedProjector]");
            }

            return;
        }

        if (chainedAttributeData is not null)
        {
            var location = chainedAttributeData.ApplicationSyntaxReference?
                .GetSyntax(context.CancellationToken)
                .GetLocation();

            if (location is not null)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    DiagnosticDescriptors.MissingProjectorInterface,
                    location,
                    symbol.ToDisplayString(),
                    "[ChainedProjector]",
                    "Filin.IChainedProjector<TState>"));
            }

            return;
        }

        if (implementsProjector && projectorAttributeData is null)
        {
            ReportMissingAttribute(
                context,
                symbol,
                "Filin.IProjector<TState>",
                "[Projector]");
            return;
        }

        if (!implementsProjector && projectorAttributeData is not null)
        {
            var location = projectorAttributeData.ApplicationSyntaxReference?
                .GetSyntax(context.CancellationToken)
                .GetLocation();

            if (location is null)
            {
                return;
            }

            context.ReportDiagnostic(Diagnostic.Create(
                DiagnosticDescriptors.MissingProjectorInterface,
                location,
                symbol.ToDisplayString(),
                "[Projector]",
                "Filin.IProjector<TState>"));
        }
    }

    static void ReportMissingAttribute(
        SymbolAnalysisContext context,
        INamedTypeSymbol symbol,
        string interfaceName,
        string attributeName)
    {
        var location = symbol.Locations.FirstOrDefault(static x => x.IsInSource);

        if (location is null)
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            DiagnosticDescriptors.MissingProjectorAttribute,
            location,
            symbol.ToDisplayString(),
            interfaceName,
            attributeName));
    }

    static bool ImplementsInterface(INamedTypeSymbol symbol, INamedTypeSymbol interfaceType)
    {
        if (SymbolEqualityComparer.Default.Equals(symbol.OriginalDefinition, interfaceType))
        {
            return true;
        }

        foreach (var implementedInterface in symbol.AllInterfaces)
        {
            if (SymbolEqualityComparer.Default.Equals(implementedInterface.OriginalDefinition, interfaceType))
            {
                return true;
            }
        }

        return false;
    }

    static AttributeData? FindAttribute(INamedTypeSymbol symbol, INamedTypeSymbol attributeType)
    {
        foreach (var attribute in symbol.GetAttributes())
        {
            if (SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, attributeType))
            {
                return attribute;
            }
        }

        return null;
    }
}
