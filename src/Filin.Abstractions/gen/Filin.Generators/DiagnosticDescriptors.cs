using System.Resources;

using Microsoft.CodeAnalysis;

namespace Filin.Generators;

static class DiagnosticDescriptors
{
    internal const string MissingPartialModifierId = "FILIN101";
    internal const string MissingDeciderAttributeId = "FILIN201";
    internal const string MissingDeciderInterfaceId = "FILIN202";
    internal const string MissingProjectorAttributeId = "FILIN203";
    internal const string MissingProjectorInterfaceId = "FILIN204";
    internal const string InvalidProjectorNameId = "FILIN205";
    internal const string InvalidChainedProjectorId = "FILIN206";
    internal const string InvalidChainStageTagId = "FILIN207";
    internal const string DuplicateChainStageEventTypeId = "FILIN208";
    internal const string UnknownQueryEventTypeId = "FILIN301";
    internal const string InvalidEventTypeNameId = "FILIN302";
    internal const string UnusedEventTypeId = "FILIN303";
    internal const string DuplicateEventTypeId = "FILIN304";
    internal const string UnmatchedQueryTagParameterId = "FILIN401";
    internal const string UnmatchedQueryTagId = "FILIN402";
    internal const string MissingQueryEventTypesId = "FILIN403";
    internal const string MissingProjectorQueryEventTypesId = "FILIN404";
    internal const string UnusedCommandQueryEventTagId = "FILIN501";
    internal const string InvalidTagNameId = "FILIN502";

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
        helpLinkUri: AnalyzerRulesHelpUri + "#filin101");

    internal static readonly DiagnosticDescriptor MissingDeciderAttribute = new(
        id: MissingDeciderAttributeId,
        title: Localize("MissingDeciderAttributeTitle"),
        messageFormat: Localize("MissingDeciderAttributeMessageFormat"),
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Localize("MissingDeciderAttributeDescription"),
        helpLinkUri: AnalyzerRulesHelpUri + "#filin201");

    internal static readonly DiagnosticDescriptor MissingDeciderInterface = new(
        id: MissingDeciderInterfaceId,
        title: Localize("MissingDeciderInterfaceTitle"),
        messageFormat: Localize("MissingDeciderInterfaceMessageFormat"),
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Localize("MissingDeciderInterfaceDescription"),
        helpLinkUri: AnalyzerRulesHelpUri + "#filin202");

    internal static readonly DiagnosticDescriptor MissingProjectorAttribute = new(
        id: MissingProjectorAttributeId,
        title: Localize("MissingProjectorAttributeTitle"),
        messageFormat: Localize("MissingProjectorAttributeMessageFormat"),
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Localize("MissingProjectorAttributeDescription"),
        helpLinkUri: AnalyzerRulesHelpUri + "#filin203");

    internal static readonly DiagnosticDescriptor MissingProjectorInterface = new(
        id: MissingProjectorInterfaceId,
        title: Localize("MissingProjectorInterfaceTitle"),
        messageFormat: Localize("MissingProjectorInterfaceMessageFormat"),
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Localize("MissingProjectorInterfaceDescription"),
        helpLinkUri: AnalyzerRulesHelpUri + "#filin204");

    internal static readonly DiagnosticDescriptor InvalidProjectorName = new(
        id: InvalidProjectorNameId,
        title: Localize("InvalidProjectorNameTitle"),
        messageFormat: Localize("InvalidProjectorNameMessageFormat"),
        category: "Naming",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Localize("InvalidProjectorNameDescription"),
        helpLinkUri: AnalyzerRulesHelpUri + "#filin205");

    internal static readonly DiagnosticDescriptor InvalidChainedProjector = new(
        id: InvalidChainedProjectorId,
        title: Localize("InvalidChainedProjectorTitle"),
        messageFormat: Localize("InvalidChainedProjectorMessageFormat"),
        category: "Design",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Localize("InvalidChainedProjectorDescription"),
        helpLinkUri: AnalyzerRulesHelpUri + "#filin206");

    internal static readonly DiagnosticDescriptor InvalidChainStageTag = new(
        id: InvalidChainStageTagId,
        title: Localize("InvalidChainStageTagTitle"),
        messageFormat: Localize("InvalidChainStageTagMessageFormat"),
        category: "Design",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Localize("InvalidChainStageTagDescription"),
        helpLinkUri: AnalyzerRulesHelpUri + "#filin207");

    internal static readonly DiagnosticDescriptor DuplicateChainStageEventType = new(
        id: DuplicateChainStageEventTypeId,
        title: Localize("DuplicateChainStageEventTypeTitle"),
        messageFormat: Localize("DuplicateChainStageEventTypeMessageFormat"),
        category: "Design",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Localize("DuplicateChainStageEventTypeDescription"),
        helpLinkUri: AnalyzerRulesHelpUri + "#filin208");

    internal static readonly DiagnosticDescriptor UnknownQueryEventType = new(
        id: UnknownQueryEventTypeId,
        title: Localize("UnknownQueryEventTypeTitle"),
        messageFormat: Localize("UnknownQueryEventTypeMessageFormat"),
        category: "Design",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Localize("UnknownQueryEventTypeDescription"),
        helpLinkUri: AnalyzerRulesHelpUri + "#filin301");

    internal static readonly DiagnosticDescriptor InvalidEventTypeName = new(
        id: InvalidEventTypeNameId,
        title: Localize("InvalidEventTypeNameTitle"),
        messageFormat: Localize("InvalidEventTypeNameMessageFormat"),
        category: "Naming",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Localize("InvalidEventTypeNameDescription"),
        helpLinkUri: AnalyzerRulesHelpUri + "#filin302");

    internal static readonly DiagnosticDescriptor UnusedEventType = new(
        id: UnusedEventTypeId,
        title: Localize("UnusedEventTypeTitle"),
        messageFormat: Localize("UnusedEventTypeMessageFormat"),
        category: "Design",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Localize("UnusedEventTypeDescription"),
        helpLinkUri: AnalyzerRulesHelpUri + "#filin303");

    internal static readonly DiagnosticDescriptor DuplicateEventType = new(
        id: DuplicateEventTypeId,
        title: Localize("DuplicateEventTypeTitle"),
        messageFormat: Localize("DuplicateEventTypeMessageFormat"),
        category: "Design",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Localize("DuplicateEventTypeDescription"),
        helpLinkUri: AnalyzerRulesHelpUri + "#filin304");

    internal static readonly DiagnosticDescriptor UnmatchedQueryTagParameter = new(
        id: UnmatchedQueryTagParameterId,
        title: Localize("UnmatchedQueryTagParameterTitle"),
        messageFormat: Localize("UnmatchedQueryTagParameterMessageFormat"),
        category: "Design",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Localize("UnmatchedQueryTagParameterDescription"),
        helpLinkUri: AnalyzerRulesHelpUri + "#filin401");

    internal static readonly DiagnosticDescriptor UnmatchedQueryTag = new(
        id: UnmatchedQueryTagId,
        title: Localize("UnmatchedQueryTagTitle"),
        messageFormat: Localize("UnmatchedQueryTagMessageFormat"),
        category: "Design",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Localize("UnmatchedQueryTagDescription"),
        helpLinkUri: AnalyzerRulesHelpUri + "#filin402");

    internal static readonly DiagnosticDescriptor MissingQueryEventTypes = new(
        id: MissingQueryEventTypesId,
        title: Localize("MissingQueryEventTypesTitle"),
        messageFormat: Localize("MissingQueryEventTypesMessageFormat"),
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Localize("MissingQueryEventTypesDescription"),
        helpLinkUri: AnalyzerRulesHelpUri + "#filin403");

    internal static readonly DiagnosticDescriptor MissingProjectorQueryEventTypes = new(
        id: MissingProjectorQueryEventTypesId,
        title: Localize("MissingProjectorQueryEventTypesTitle"),
        messageFormat: Localize("MissingProjectorQueryEventTypesMessageFormat"),
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Localize("MissingProjectorQueryEventTypesDescription"),
        helpLinkUri: AnalyzerRulesHelpUri + "#filin404");

    internal static readonly DiagnosticDescriptor UnusedCommandQueryEventTag = new(
        id: UnusedCommandQueryEventTagId,
        title: Localize("UnusedCommandQueryEventTagTitle"),
        messageFormat: Localize("UnusedCommandQueryEventTagMessageFormat"),
        category: "Design",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Localize("UnusedCommandQueryEventTagDescription"),
        helpLinkUri: AnalyzerRulesHelpUri + "#filin501");

    internal static readonly DiagnosticDescriptor InvalidTagName = new(
        id: InvalidTagNameId,
        title: Localize("InvalidTagNameTitle"),
        messageFormat: Localize("InvalidTagNameMessageFormat"),
        category: "Naming",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Localize("InvalidTagNameDescription"),
        helpLinkUri: AnalyzerRulesHelpUri + "#filin502");

    static LocalizableResourceString Localize(string resourceName) =>
        new(resourceName, ResourceManager, typeof(DiagnosticDescriptors));
}
