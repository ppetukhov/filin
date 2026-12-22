using Microsoft.CodeAnalysis;

namespace Filin.Generators;

static class DiagnosticDescriptors
{
    internal static readonly DiagnosticDescriptor MissingPartialForGetTags = new(
        id: "FILIN001",
        title: "Type implementing IWithQueryTags must be partial",
        messageFormat: "Type '{0}' implements IWithQueryTags and has no GetTags() implementation. Mark it as partial so the generator can generate GetTags().",
        category: "Filin.Generators",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true);
}
