using System.Resources;

using Microsoft.CodeAnalysis;

namespace Filin.Generators;

static class DiagnosticDescriptors
{
    internal const string MissingPartialModifierId = "FILIN001";
    internal const string MissingDeciderAttributeId = "FILIN002";
    internal const string MissingDeciderInterfaceId = "FILIN003";
    internal const string MissingProjectorIdAttributeId = "FILIN004";
    internal const string MissingProjectorInterfaceId = "FILIN005";
    internal const string UnknownQueryEventTypeId = "FILIN006";
    internal const string InvalidEventTypeNameId = "FILIN007";
    internal const string UnusedEventTypeId = "FILIN008";
    internal const string DuplicateEventTypeId = "FILIN009";
    internal const string UnmatchedQueryTagParameterId = "FILIN010";
    internal const string UnmatchedQueryTagId = "FILIN011";
    internal const string MissingQueryEventTypesId = "FILIN012";
    internal const string MissingProjectorQueryEventTypesId = "FILIN013";
    internal const string UnusedCommandQueryEventTagId = "FILIN014";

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

    internal static readonly DiagnosticDescriptor MissingProjectorIdAttribute = new(
        id: MissingProjectorIdAttributeId,
        title: Localize("MissingProjectorIdAttributeTitle"),
        messageFormat: Localize("MissingProjectorIdAttributeMessageFormat"),
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Localize("MissingProjectorIdAttributeDescription"),
        helpLinkUri: AnalyzerRulesHelpUri + "#filin004");

    internal static readonly DiagnosticDescriptor MissingProjectorInterface = new(
        id: MissingProjectorInterfaceId,
        title: Localize("MissingProjectorInterfaceTitle"),
        messageFormat: Localize("MissingProjectorInterfaceMessageFormat"),
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Localize("MissingProjectorInterfaceDescription"),
        helpLinkUri: AnalyzerRulesHelpUri + "#filin005");

    internal static readonly DiagnosticDescriptor UnknownQueryEventType = new(
        id: UnknownQueryEventTypeId,
        title: Localize("UnknownQueryEventTypeTitle"),
        messageFormat: Localize("UnknownQueryEventTypeMessageFormat"),
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Localize("UnknownQueryEventTypeDescription"),
        helpLinkUri: AnalyzerRulesHelpUri + "#filin006");

    internal static readonly DiagnosticDescriptor InvalidEventTypeName = new(
        id: InvalidEventTypeNameId,
        title: Localize("InvalidEventTypeNameTitle"),
        messageFormat: Localize("InvalidEventTypeNameMessageFormat"),
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Localize("InvalidEventTypeNameDescription"),
        helpLinkUri: AnalyzerRulesHelpUri + "#filin007");

    internal static readonly DiagnosticDescriptor UnusedEventType = new(
        id: UnusedEventTypeId,
        title: Localize("UnusedEventTypeTitle"),
        messageFormat: Localize("UnusedEventTypeMessageFormat"),
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Localize("UnusedEventTypeDescription"),
        helpLinkUri: AnalyzerRulesHelpUri + "#filin008");

    internal static readonly DiagnosticDescriptor DuplicateEventType = new(
        id: DuplicateEventTypeId,
        title: Localize("DuplicateEventTypeTitle"),
        messageFormat: Localize("DuplicateEventTypeMessageFormat"),
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Localize("DuplicateEventTypeDescription"),
        helpLinkUri: AnalyzerRulesHelpUri + "#filin009");

    internal static readonly DiagnosticDescriptor UnmatchedQueryTagParameter = new(
        id: UnmatchedQueryTagParameterId,
        title: Localize("UnmatchedQueryTagParameterTitle"),
        messageFormat: Localize("UnmatchedQueryTagParameterMessageFormat"),
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Localize("UnmatchedQueryTagParameterDescription"),
        helpLinkUri: AnalyzerRulesHelpUri + "#filin010");

    internal static readonly DiagnosticDescriptor UnmatchedQueryTag = new(
        id: UnmatchedQueryTagId,
        title: Localize("UnmatchedQueryTagTitle"),
        messageFormat: Localize("UnmatchedQueryTagMessageFormat"),
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Localize("UnmatchedQueryTagDescription"),
        helpLinkUri: AnalyzerRulesHelpUri + "#filin011");

    internal static readonly DiagnosticDescriptor MissingQueryEventTypes = new(
        id: MissingQueryEventTypesId,
        title: Localize("MissingQueryEventTypesTitle"),
        messageFormat: Localize("MissingQueryEventTypesMessageFormat"),
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Localize("MissingQueryEventTypesDescription"),
        helpLinkUri: AnalyzerRulesHelpUri + "#filin012");

    internal static readonly DiagnosticDescriptor MissingProjectorQueryEventTypes = new(
        id: MissingProjectorQueryEventTypesId,
        title: Localize("MissingProjectorQueryEventTypesTitle"),
        messageFormat: Localize("MissingProjectorQueryEventTypesMessageFormat"),
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Localize("MissingProjectorQueryEventTypesDescription"),
        helpLinkUri: AnalyzerRulesHelpUri + "#filin013");

    internal static readonly DiagnosticDescriptor UnusedCommandQueryEventTag = new(
        id: UnusedCommandQueryEventTagId,
        title: Localize("UnusedCommandQueryEventTagTitle"),
        messageFormat: Localize("UnusedCommandQueryEventTagMessageFormat"),
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Localize("UnusedCommandQueryEventTagDescription"),
        helpLinkUri: AnalyzerRulesHelpUri + "#filin014");

    static LocalizableResourceString Localize(string resourceName) =>
        new(resourceName, ResourceManager, typeof(DiagnosticDescriptors));
}
