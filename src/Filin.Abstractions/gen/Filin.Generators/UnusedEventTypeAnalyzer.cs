using System.Collections.Immutable;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Filin.Generators;

/// <summary>
/// Reports event types declared with <c>[EventType]</c> that no <c>[QueryEventTypes]</c> declaration
/// references, including their version.
/// </summary>
#pragma warning disable RS1038
[DiagnosticAnalyzer(LanguageNames.CSharp)]
#pragma warning restore RS1038
public sealed class UnusedEventTypeAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        [DiagnosticDescriptors.UnusedEventType];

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
            var queryEventTypesAttribute = context.Compilation.GetTypeByMetadataName(Constants.QueryEventTypesAttribute);

            if (eventTypeAttribute is null || queryEventTypesAttribute is null)
            {
                return;
            }

            var catalog = new Lazy<EventTypeUsageCatalog>(
                () => EventTypeUsageCatalog.Create(context.Compilation, queryEventTypesAttribute),
                LazyThreadSafetyMode.ExecutionAndPublication);

            context.RegisterSyntaxNodeAction(
                syntaxContext => AnalyzeAttribute(syntaxContext, eventTypeAttribute, catalog),
                SyntaxKind.Attribute);
        });
    }

    static void AnalyzeAttribute(
        SyntaxNodeAnalysisContext context,
        INamedTypeSymbol eventTypeAttribute,
        Lazy<EventTypeUsageCatalog> catalog)
    {
        var attribute = (AttributeSyntax)context.Node;
        var semanticModel = context.SemanticModel;

        if (attribute.ArgumentList is null ||
            semanticModel.GetSymbolInfo(attribute, context.CancellationToken).Symbol is not IMethodSymbol constructor ||
            !SymbolEqualityComparer.Default.Equals(constructor.ContainingType, eventTypeAttribute))
        {
            return;
        }

        string? rawName = null;
        var version = 0u;
        var versionSpecified = false;
        var arguments = attribute.ArgumentList.Arguments;

        for (var index = 0; index < arguments.Count; index++)
        {
            var argument = arguments[index];
            var parameter = QueryEventTypesSyntax.GetParameter(constructor, index, argument);

            if (parameter is null)
            {
                continue;
            }

            context.CancellationToken.ThrowIfCancellationRequested();

            var constantValue = semanticModel.GetConstantValue(argument.Expression, context.CancellationToken);

            if (parameter.Type.SpecialType == SpecialType.System_String)
            {
                if (!constantValue.HasValue || constantValue.Value is not string name)
                {
                    return;
                }

                rawName = name;
            }
            else if (parameter.Type.SpecialType == SpecialType.System_UInt32)
            {
                if (!constantValue.HasValue || !TryGetUInt32(constantValue.Value, out var declaredVersion))
                {
                    return;
                }

                version = declaredVersion;
                versionSpecified = true;
            }
        }

        if (!EventTypeNameValidation.IsValidEventTypeName(rawName, versionSpecified))
        {
            return;
        }

        var canonicalName = EventTypeNameValidation.GetCanonicalName(rawName!, version);

        if (catalog.Value.Contains(canonicalName))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            DiagnosticDescriptors.UnusedEventType,
            attribute.GetLocation(),
            canonicalName));
    }

    static bool TryGetUInt32(object? value, out uint result)
    {
        switch (value)
        {
            case uint uintValue:
                result = uintValue;
                return true;
            case int intValue when intValue >= 0:
                result = (uint)intValue;
                return true;
            case ushort ushortValue:
                result = ushortValue;
                return true;
            case byte byteValue:
                result = byteValue;
                return true;
            case short shortValue when shortValue >= 0:
                result = (uint)shortValue;
                return true;
            case sbyte sbyteValue when sbyteValue >= 0:
                result = (uint)sbyteValue;
                return true;
            default:
                result = 0;
                return false;
        }
    }
}
