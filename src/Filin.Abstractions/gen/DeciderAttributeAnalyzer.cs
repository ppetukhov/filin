using System.Collections.Immutable;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Filin.Generators;

/// <summary>
/// Reports mismatches between types implementing <c>Filin.IDecider&lt;TCommand, TState&gt;</c>
/// and the presence of the <c>[Decider]</c> attribute.
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class DeciderAttributeAnalyzer : DiagnosticAnalyzer
{
    const string IDeciderMetadataName = "Filin.IDecider`2";
    const string DeciderAttributeMetadataName = "Filin.DeciderAttribute";

    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        [DiagnosticDescriptors.MissingDeciderAttribute, DiagnosticDescriptors.MissingDeciderInterface];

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
            symbol.TypeKind is not (TypeKind.Class or TypeKind.Struct))
        {
            return;
        }

        var implementsDecider = ImplementsDecider(symbol, deciderType);
        var deciderAttributeData = FindDeciderAttribute(symbol, deciderAttribute);

        if (implementsDecider && deciderAttributeData is null)
        {
            var location = symbol.Locations.FirstOrDefault(static x => x.IsInSource);

            if (location is not null)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    DiagnosticDescriptors.MissingDeciderAttribute,
                    location,
                    symbol.ToDisplayString()));
            }

            return;
        }

        if (!implementsDecider && deciderAttributeData is not null)
        {
            var location = deciderAttributeData.ApplicationSyntaxReference?
                .GetSyntax(context.CancellationToken)
                .GetLocation();

            if (location is null)
            {
                return;
            }

            context.ReportDiagnostic(Diagnostic.Create(
                DiagnosticDescriptors.MissingDeciderInterface,
                location,
                symbol.ToDisplayString()));
        }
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

    static AttributeData? FindDeciderAttribute(INamedTypeSymbol symbol, INamedTypeSymbol deciderAttribute)
    {
        foreach (var attribute in symbol.GetAttributes())
        {
            if (SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, deciderAttribute))
            {
                return attribute;
            }
        }

        return null;
    }
}
