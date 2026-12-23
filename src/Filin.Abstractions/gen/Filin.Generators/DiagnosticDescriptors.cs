using System.Resources;

using Microsoft.CodeAnalysis;

namespace Filin.Generators;

static class DiagnosticDescriptors
{
    internal const string MissingPartialModifierId = "FILIN001";
    internal const string MissingDeciderAttributeId = "FILIN002";
    internal const string MissingDeciderInterfaceId = "FILIN003";

    const string AnalyzerRulesHelpUri = "https://github.com/ppetukhov/filin/blob/main/docs/en/analyzer-rules.md";

    static readonly ResourceManager ResourceManager = new("Filin.Generators.Resources", typeof(DiagnosticDescriptors).Assembly);

    internal static readonly DiagnosticDescriptor MissingPartialModifier = new(
        id: MissingPartialModifierId,
        title: Localize("MissingPartialModifierTitle"),
        messageFormat: Localize("MissingPartialModifierMessageFormat"),
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Localize("MissingPartialModifierDescription"),
        helpLinkUri: AnalyzerRulesHelpUri + "#filin001");

    internal static readonly DiagnosticDescriptor MissingDeciderAttribute = new(
        id: MissingDeciderAttributeId,
        title: Localize("MissingDeciderAttributeTitle"),
        messageFormat: Localize("MissingDeciderAttributeMessageFormat"),
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Localize("MissingDeciderAttributeDescription"),
        helpLinkUri: AnalyzerRulesHelpUri + "#filin002");

    internal static readonly DiagnosticDescriptor MissingDeciderInterface = new(
        id: MissingDeciderInterfaceId,
        title: Localize("MissingDeciderInterfaceTitle"),
        messageFormat: Localize("MissingDeciderInterfaceMessageFormat"),
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Localize("MissingDeciderInterfaceDescription"),
        helpLinkUri: AnalyzerRulesHelpUri + "#filin003");

    static LocalizableResourceString Localize(string resourceName) =>
        new(resourceName, ResourceManager, typeof(DiagnosticDescriptors));
}
