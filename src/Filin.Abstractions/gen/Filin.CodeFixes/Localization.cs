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

    internal static string AddProjectorIdAttributeTitle =>
        GetString("AddProjectorIdAttributeTitle", "Add [ProjectorId] attribute");

    internal static string RemoveProjectorIdAttributeTitle =>
        GetString("RemoveProjectorIdAttributeTitle", "Remove [ProjectorId] attribute");

    internal static string GetImplementProjectorInterfaceTitle(string stateTypeName)
    {
        var culture = CurrentCulture;
        var format = ResourceManager.GetString("ImplementProjectorInterfaceTitleFormat", culture) ??
            "Implement IProjector<{0}>";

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

    internal static string GetIncreaseEventTypeVersionTitle(uint version)
    {
        var culture = CurrentCulture;
        var format = ResourceManager.GetString("IncreaseEventTypeVersionTitleFormat", culture) ??
            "Increase version to {0}";

        return string.Format(culture, format, version);
    }

    internal static string IncreaseEventTypeVersionsFixAllTitle =>
        GetString("IncreaseEventTypeVersionsFixAllTitle", "Increase event type versions");

    internal static string GetReplaceQueryEventTypeTitle(string eventTypeName)
    {
        var culture = CurrentCulture;
        var format = ResourceManager.GetString("ReplaceQueryEventTypeTitleFormat", culture) ??
            "Replace with '{0}'";

        return string.Format(culture, format, eventTypeName);
    }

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
