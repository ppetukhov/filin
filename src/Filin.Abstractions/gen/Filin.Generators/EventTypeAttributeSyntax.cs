using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Filin.Generators;

/// <summary>
/// Resolves constant event type declarations from <c>[EventType]</c> attribute syntax.
/// </summary>
static class EventTypeAttributeSyntax
{
    internal static bool TryGetDeclaration(
        SemanticModel semanticModel,
        AttributeSyntax attribute,
        INamedTypeSymbol eventTypeAttribute,
        CancellationToken cancellationToken,
        out EventTypeDeclarationSyntax declaration)
    {
        declaration = default;

        if (attribute.ArgumentList is null ||
            semanticModel.GetSymbolInfo(attribute, cancellationToken).Symbol is not IMethodSymbol constructor ||
            !SymbolEqualityComparer.Default.Equals(constructor.ContainingType, eventTypeAttribute))
        {
            return false;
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

            cancellationToken.ThrowIfCancellationRequested();

            var constantValue = semanticModel.GetConstantValue(argument.Expression, cancellationToken);

            if (parameter.Type.SpecialType == SpecialType.System_String)
            {
                if (!constantValue.HasValue || constantValue.Value is not string name)
                {
                    return false;
                }

                rawName = name;
            }
            else if (parameter.Type.SpecialType == SpecialType.System_UInt32)
            {
                if (!constantValue.HasValue || !TryGetUInt32(constantValue.Value, out var declaredVersion))
                {
                    return false;
                }

                version = declaredVersion;
                versionSpecified = true;
            }
        }

        if (rawName is null)
        {
            return false;
        }

        declaration = new EventTypeDeclarationSyntax(
            constructor,
            rawName,
            version,
            versionSpecified,
            EventTypeNameValidation.GetCanonicalName(rawName, version));

        return true;
    }

    internal static bool HasVersionParameter(IMethodSymbol constructor)
    {
        foreach (var parameter in constructor.Parameters)
        {
            if (parameter.Type.SpecialType == SpecialType.System_UInt32)
            {
                return true;
            }
        }

        return false;
    }

    internal static bool TryGetUInt32(object? value, out uint result)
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

readonly record struct EventTypeDeclarationSyntax(
    IMethodSymbol Constructor,
    string Name,
    uint Version,
    bool VersionSpecified,
    string CanonicalName);
