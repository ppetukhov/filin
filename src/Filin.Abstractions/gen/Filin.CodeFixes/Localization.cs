using System.Globalization;
using System.Resources;

namespace Filin.CodeFixes;

static class Localization
{
    static readonly ResourceManager ResourceManager = new("Filin.CodeFixes.Resources", typeof(Localization).Assembly);

    internal static string AddPartialModifierTitle =>
        GetString("AddPartialModifierTitle", "Add 'partial' modifier");

    internal static string AddDeciderAttributeTitle =>
        GetString("AddDeciderAttributeTitle", "Add [Decider] attribute");

    internal static string RemoveDeciderAttributeTitle =>
        GetString("RemoveDeciderAttributeTitle", "Remove [Decider] attribute");

    internal static string GetImplementDeciderInterfaceTitle(string commandTypeName, string stateTypeName)
    {
        var culture = CurrentCulture;
        var format = ResourceManager.GetString("ImplementDeciderInterfaceTitleFormat", culture) ??
            "Implement IDecider<{0}, {1}>";

        return string.Format(culture, format, commandTypeName, stateTypeName);
    }

    internal static string AddProjectorAttributeTitle =>
        GetString("AddProjectorAttributeTitle", "Add [Projector] attribute");

    internal static string RemoveProjectorAttributeTitle =>
        GetString("RemoveProjectorAttributeTitle", "Remove [Projector] attribute");

    internal static string GetImplementProjectorInterfaceTitle(string stateTypeName)
    {
        var culture = CurrentCulture;
        var format = ResourceManager.GetString("ImplementProjectorInterfaceTitleFormat", culture) ??
            "Implement IProjector<{0}>";

        return string.Format(culture, format, stateTypeName);
    }

    internal static string AddChainedProjectorAttributeTitle =>
        GetString("AddChainedProjectorAttributeTitle", "Add [ChainedProjector] attribute");

    internal static string RemoveChainedProjectorAttributeTitle =>
        GetString("RemoveChainedProjectorAttributeTitle", "Remove [ChainedProjector] attribute");

    internal static string GetImplementChainedProjectorInterfaceTitle(string stateTypeName)
    {
        var culture = CurrentCulture;
        var format = ResourceManager.GetString("ImplementChainedProjectorInterfaceTitleFormat", culture) ??
            "Implement IChainedProjector<{0}>";

        return string.Format(culture, format, stateTypeName);
    }

    internal static string RemoveQueryEventTypeTitle =>
        GetString("RemoveQueryEventTypeTitle", "Remove invalid event type from [QueryEventTypes]");

    internal static string RemoveQueryTagParameterTitle =>
        GetString("RemoveQueryTagParameterTitle", "Remove unmatched tag parameter from [QueryTagParameters]");

    internal static string RemoveQueryTagTitle =>
        GetString("RemoveQueryTagTitle", "Remove unmatched tag from [QueryTags]");

    internal static string RemoveEventTypeAttributeTitle =>
        GetString("RemoveEventTypeAttributeTitle", "Remove [EventType] attribute");

    internal static string MoveEventTypeVersionToArgumentTitle =>
        GetString("MoveEventTypeVersionToArgumentTitle", "Move version to the [EventType] argument");

    internal static string GetIncreaseEventTypeVersionTitle(uint version)
    {
        var culture = CurrentCulture;
        var format = ResourceManager.GetString("IncreaseEventTypeVersionTitleFormat", culture) ??
            "Increase version to {0}";

        return string.Format(culture, format, version);
    }

    internal static string IncreaseEventTypeVersionsFixAllTitle =>
        GetString("IncreaseEventTypeVersionsFixAllTitle", "Increase duplicate event type versions");

    internal static string GetReplaceQueryEventTypeTitle(string eventTypeName)
    {
        var culture = CurrentCulture;
        var format = ResourceManager.GetString("ReplaceQueryEventTypeTitleFormat", culture) ??
            "Use event type '{0}'";

        return string.Format(culture, format, eventTypeName);
    }

    internal static string GetAddQueryEventTypesTitle(int queryId)
    {
        var culture = CurrentCulture;
        var format = ResourceManager.GetString("AddQueryEventTypesTitleFormat", culture) ??
            "Add [QueryEventTypes({0})] to allow any event type";

        return string.Format(culture, format, queryId);
    }

    internal static string GetChangeQueryIdTitle(int queryId)
    {
        var culture = CurrentCulture;
        var format = ResourceManager.GetString("ChangeQueryIdTitleFormat", culture) ??
            "Use existing query id {0}";

        return string.Format(culture, format, queryId);
    }

    internal static string GetRemoveQueryAttributeTitle(string attributeName)
    {
        var culture = CurrentCulture;
        var format = ResourceManager.GetString("RemoveQueryAttributeTitleFormat", culture) ??
            "Remove [{0}]";

        return string.Format(culture, format, attributeName);
    }

    internal static string AddProjectorQueryEventTypesTitle =>
        GetString("AddProjectorQueryEventTypesTitle", "Add [QueryEventTypes] to allow any event type");

    internal static string AddQueryEventTypesFixAllTitle =>
        GetString("AddQueryEventTypesFixAllTitle", "Add [QueryEventTypes] attributes to allow any event type");

    internal static string GetChangeQueryIdFixAllTitle(int queryId)
    {
        var culture = CurrentCulture;
        var format = ResourceManager.GetString("ChangeQueryIdFixAllTitleFormat", culture) ??
            "Use existing query id {0}";

        return string.Format(culture, format, queryId);
    }

    internal static string RemoveQueryAttributeFixAllTitle =>
        GetString("RemoveQueryAttributeFixAllTitle", "Remove query attributes without matching [QueryEventTypes]");

    internal static string RemoveEventTagTitle =>
        GetString("RemoveEventTagTitle", "Remove [EventTag] attribute");

    internal static string GetReplaceEventTagTitle(string tag)
    {
        var culture = CurrentCulture;
        var format = ResourceManager.GetString("ReplaceEventTagTitleFormat", culture) ??
            "Use projector tag '{0}'";

        return string.Format(culture, format, tag);
    }

    internal static string GetReplaceInvalidTagTitle(string tag)
    {
        var culture = CurrentCulture;
        var format = ResourceManager.GetString("ReplaceInvalidTagTitleFormat", culture) ??
            "Replace with tag '{0}'";

        return string.Format(culture, format, tag);
    }

    internal static string ReplaceInvalidTagsFixAllTitle =>
        GetString("ReplaceInvalidTagsFixAllTitle", "Replace invalid tags with sanitized names");

    internal static string RemoveInvalidEventTagTitle =>
        GetString("RemoveInvalidEventTagTitle", "Remove [EventTag] attribute");

    internal static string RemoveInvalidQueryTagTitle =>
        GetString("RemoveInvalidQueryTagTitle", "Remove invalid tag from [QueryTags]");

    internal static string RemoveInvalidQueryTagParameterTitle =>
        GetString("RemoveInvalidQueryTagParameterTitle", "Remove invalid tag parameter from [QueryTagParameters]");

    internal static string RemoveInvalidTagFromTitle =>
        GetString("RemoveInvalidTagFromTitle", "Remove From argument from [QueryTagParameters]");

    internal static string GetReplaceInvalidProjectorNameTitle(string projectorName)
    {
        var culture = CurrentCulture;
        var format = ResourceManager.GetString("ReplaceInvalidProjectorNameTitleFormat", culture) ??
            "Replace with projector name '{0}'";

        return string.Format(culture, format, projectorName);
    }

    internal static string RemoveInvalidProjectorAttributeTitle =>
        GetString("RemoveInvalidProjectorAttributeTitle", "Remove [Projector] attribute");

    internal static string MoveProjectorVersionToArgumentTitle =>
        GetString("MoveProjectorVersionToArgumentTitle", "Move version to the [Projector] argument");

    internal static string RemoveInvalidChainedProjectorAttributeTitle =>
        GetString("RemoveInvalidChainedProjectorAttributeTitle", "Remove [ChainedProjector] attribute");

    internal static string MoveProjectorVersionToChainedArgumentTitle =>
        GetString("MoveProjectorVersionToChainedArgumentTitle", "Move version to the [ChainedProjector] argument");

    static string GetString(string resourceName, string fallback) =>
        ResourceManager.GetString(resourceName, CurrentCulture) ?? fallback;

    static CultureInfo CurrentCulture
    {
        get
        {
#pragma warning disable RS1035
            return CultureInfo.CurrentUICulture;
#pragma warning restore RS1035
        }
    }
}
