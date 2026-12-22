using System.Collections.Immutable;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Filin.Generators;

/// <summary>
/// Reports types that implement <c>Filin.IDecider&lt;TCommand, TState&gt;</c> without the <c>[Decider]</c> attribute.
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class DeciderAttributeAnalyzer : DiagnosticAnalyzer
{
    const string IDeciderMetadataName = "Filin.IDecider`2";
    const string DeciderAttributeMetadataName = "Filin.DeciderAttribute";

    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [DiagnosticDescriptors.MissingDeciderAttribute];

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
            var deciderType = context.Compilation.GetTypeByMetadataName(IDeciderMetadataName);
            var deciderAttribute = context.Compilation.GetTypeByMetadataName(DeciderAttributeMetadataName);

            if (deciderType is null || deciderAttribute is null)
            {
                return;
            }

            context.RegisterSymbolAction(
                symbolContext => AnalyzeSymbol(symbolContext, deciderType, deciderAttribute),
                SymbolKind.NamedType);
        });
    }

    static void AnalyzeSymbol(SymbolAnalysisContext context, INamedTypeSymbol deciderType, INamedTypeSymbol deciderAttribute)
    {
        if (context.Symbol is not INamedTypeSymbol symbol ||
            symbol.TypeKind is not (TypeKind.Class or TypeKind.Struct) ||
            !ImplementsDecider(symbol, deciderType) ||
            HasDeciderAttribute(symbol, deciderAttribute))
        {
            return;
        }

        var location = symbol.Locations.FirstOrDefault(static x => x.IsInSource);

        if (location is null)
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            DiagnosticDescriptors.MissingDeciderAttribute,
            location,
            symbol.ToDisplayString()));
    }

    static bool ImplementsDecider(INamedTypeSymbol symbol, INamedTypeSymbol deciderType)
    {
        if (SymbolEqualityComparer.Default.Equals(symbol.OriginalDefinition, deciderType))
        {
            return true;
        }

        foreach (var implementedInterface in symbol.Interfaces)
        {
            if (ImplementsDecider(implementedInterface, deciderType))
            {
                return true;
            }
        }

        return false;
    }

    static bool HasDeciderAttribute(INamedTypeSymbol symbol, INamedTypeSymbol deciderAttribute)
    {
        foreach (var attribute in symbol.GetAttributes())
        {
            if (SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, deciderAttribute))
            {
                return true;
            }
        }

        return false;
    }
}
