using System.Collections.Immutable;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Filin.Generators;

/// <summary>
/// Reports mismatches between types implementing <c>Filin.IProjector&lt;TState&gt;</c>
/// and the presence of the <c>[Projector]</c> attribute.
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class ProjectorAttributeAnalyzer : DiagnosticAnalyzer
{
    const string IProjectorMetadataName = "Filin.IProjector`1";
    const string ProjectorAttributeMetadataName = "Filin.ProjectorAttribute";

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
            var projectorAttribute = context.Compilation.GetTypeByMetadataName(ProjectorAttributeMetadataName);

            if (projectorType is null || projectorAttribute is null)
            {
                return;
            }

            context.RegisterSymbolAction(
                symbolContext => AnalyzeSymbol(symbolContext, projectorType, projectorAttribute),
                SymbolKind.NamedType);
        });
    }

    static void AnalyzeSymbol(SymbolAnalysisContext context, INamedTypeSymbol projectorType, INamedTypeSymbol projectorAttribute)
    {
        if (context.Symbol is not INamedTypeSymbol symbol ||
            symbol.TypeKind is not (TypeKind.Class or TypeKind.Struct))
        {
            return;
        }

        var implementsProjector = ImplementsProjector(symbol, projectorType);
        var projectorAttributeData = FindProjectorAttribute(symbol, projectorAttribute);

        if (implementsProjector && projectorAttributeData is null)
        {
            var location = symbol.Locations.FirstOrDefault(static x => x.IsInSource);

            if (location is not null)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    DiagnosticDescriptors.MissingProjectorAttribute,
                    location,
                    symbol.ToDisplayString()));
            }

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
                symbol.ToDisplayString()));
        }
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

    static AttributeData? FindProjectorAttribute(INamedTypeSymbol symbol, INamedTypeSymbol projectorAttribute)
    {
        foreach (var attribute in symbol.GetAttributes())
        {
            if (SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, projectorAttribute))
            {
                return attribute;
            }
        }

        return null;
    }
}
