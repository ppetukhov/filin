using System.Resources;

using Microsoft.CodeAnalysis;

namespace Filin.Generators;

static class DiagnosticDescriptors
{
    internal const string MissingPartialForGetTagsId = "FILIN001";
    internal const string MissingDeciderAttributeId = "FILIN002";

    static readonly ResourceManager ResourceManager = new("Filin.Generators.Resources", typeof(DiagnosticDescriptors).Assembly);

    internal static readonly DiagnosticDescriptor MissingPartialForGetTags = new(
        id: MissingPartialForGetTagsId,
        title: Localize("MissingPartialForGetTagsTitle"),
        messageFormat: Localize("MissingPartialForGetTagsMessageFormat"),
        category: "Filin.Generators",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    internal static readonly DiagnosticDescriptor MissingDeciderAttribute = new(
        id: MissingDeciderAttributeId,
        title: Localize("MissingDeciderAttributeTitle"),
        messageFormat: Localize("MissingDeciderAttributeMessageFormat"),
        category: "Filin.Generators",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    static LocalizableResourceString Localize(string resourceName) =>
        new(resourceName, ResourceManager, typeof(DiagnosticDescriptors));
}
