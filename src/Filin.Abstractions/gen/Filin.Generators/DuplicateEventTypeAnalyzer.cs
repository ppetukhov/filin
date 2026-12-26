using System.Collections.Immutable;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Filin.Generators;

/// <summary>
/// Reports <c>[EventType]</c> declarations whose canonical event type name duplicates another declaration
/// in the current compilation or its references.
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class DuplicateEventTypeAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        [DiagnosticDescriptors.DuplicateEventType];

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
            var eventTypeAttribute = context.Compilation.GetTypeByMetadataName(Constants.EventTypeAttribute);

            if (eventTypeAttribute is null)
            {
                return;
            }

            var catalog = new Lazy<EventTypeDuplicateCatalog>(
                () => EventTypeDuplicateCatalog.Create(context.Compilation, eventTypeAttribute),
                LazyThreadSafetyMode.ExecutionAndPublication);

            context.RegisterSyntaxNodeAction(
                syntaxContext => AnalyzeAttribute(syntaxContext, eventTypeAttribute, catalog),
                SyntaxKind.Attribute);
        });
    }

    static void AnalyzeAttribute(
        SyntaxNodeAnalysisContext context,
        INamedTypeSymbol eventTypeAttribute,
        Lazy<EventTypeDuplicateCatalog> catalog)
    {
        var attribute = (AttributeSyntax)context.Node;

        if (!EventTypeAttributeSyntax.TryGetDeclaration(
                context.SemanticModel,
                attribute,
                eventTypeAttribute,
                context.CancellationToken,
                out var declaration) ||
            !EventTypeNameValidation.IsValidEventTypeName(declaration.Name, declaration.VersionSpecified) ||
            !catalog.Value.HasDuplicate(declaration.CanonicalName))
        {
            return;
        }

        var nextVersion = catalog.Value.FindNextVersion(declaration.Name, declaration.Version) ?? declaration.Version;
        var currentType = attribute.FirstAncestorOrSelf<TypeDeclarationSyntax>() is { } declarationSyntax
            ? context.SemanticModel.GetDeclaredSymbol(declarationSyntax, context.CancellationToken)
            : null;
        var otherLocation = currentType is null
            ? null
            : catalog.Value.FindOtherDeclarationLocation(declaration.CanonicalName, currentType);
        ImmutableArray<Location> additionalLocations = otherLocation is null ? [] : ImmutableArray.Create(otherLocation);

        context.ReportDiagnostic(Diagnostic.Create(
            DiagnosticDescriptors.DuplicateEventType,
            attribute.GetLocation(),
            additionalLocations,
            properties: null,
            declaration.CanonicalName,
            nextVersion));
    }
}
