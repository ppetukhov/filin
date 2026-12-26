using System.Collections.Immutable;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Filin.Generators;

/// <summary>
/// Reports <c>[EventType]</c> declarations whose event type name is invalid.
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class EventTypeDeclarationAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        [DiagnosticDescriptors.InvalidEventTypeName];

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

            context.RegisterSyntaxNodeAction(
                syntaxContext => AnalyzeAttribute(syntaxContext, eventTypeAttribute),
                SyntaxKind.Attribute);
        });
    }

    static void AnalyzeAttribute(SyntaxNodeAnalysisContext context, INamedTypeSymbol eventTypeAttribute)
    {
        var attribute = (AttributeSyntax)context.Node;
        var semanticModel = context.SemanticModel;

        if (attribute.ArgumentList is null ||
            semanticModel.GetSymbolInfo(attribute, context.CancellationToken).Symbol is not IMethodSymbol constructor ||
            !SymbolEqualityComparer.Default.Equals(constructor.ContainingType, eventTypeAttribute))
        {
            return;
        }

        var arguments = attribute.ArgumentList.Arguments;
        var versionSpecified = false;

        for (var index = 0; index < arguments.Count; index++)
        {
            var argument = arguments[index];
            var parameter = QueryEventTypesSyntax.GetParameter(constructor, index, argument);

            if (parameter is not null && parameter.Type.SpecialType == SpecialType.System_UInt32)
            {
                versionSpecified = true;
                break;
            }
        }

        for (var index = 0; index < arguments.Count; index++)
        {
            var argument = arguments[index];
            var parameter = QueryEventTypesSyntax.GetParameter(constructor, index, argument);

            if (parameter is null || parameter.Type.SpecialType != SpecialType.System_String)
            {
                continue;
            }

            context.CancellationToken.ThrowIfCancellationRequested();

            var constantValue = semanticModel.GetConstantValue(argument.Expression, context.CancellationToken);

            if (!constantValue.HasValue)
            {
                continue;
            }

            if (constantValue.Value is null)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    DiagnosticDescriptors.InvalidEventTypeName,
                    argument.Expression.GetLocation(),
                    string.Empty));

                return;
            }

            if (constantValue.Value is not string rawValue ||
                EventTypeNameValidation.IsValidEventTypeName(rawValue, versionSpecified))
            {
                continue;
            }

            context.ReportDiagnostic(Diagnostic.Create(
                DiagnosticDescriptors.InvalidEventTypeName,
                argument.Expression.GetLocation(),
                rawValue));

            return;
        }
    }
}
