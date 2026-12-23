using System.Globalization;
using System.Text;

namespace Filin.Generators;

/// <summary>
/// Validates canonical event type names used by <c>[EventType]</c> and <c>[QueryEventTypes]</c>.
/// </summary>
static class EventTypeNameValidation
{
    internal static bool IsValid(string? eventTypeName)
    {
        if (eventTypeName is null || eventTypeName.Length == 0)
        {
            return false;
        }

        foreach (var character in eventTypeName)
        {
            if (char.IsWhiteSpace(character))
            {
                return false;
            }
        }

        return true;
    }

    internal static string GetCanonicalName(string eventTypeName, uint version) =>
        version == 0
            ? eventTypeName
            : eventTypeName + Constants.EventTypeVersionSeparator + version.ToString(CultureInfo.InvariantCulture);

    internal static string RemoveWhitespace(string? eventTypeName)
    {
        if (eventTypeName is null || eventTypeName.Length == 0)
        {
            return string.Empty;
        }

        var builder = new StringBuilder(eventTypeName.Length);

        foreach (var character in eventTypeName)
        {
            if (!char.IsWhiteSpace(character))
            {
                builder.Append(character);
            }
        }

        return builder.ToString();
    }
}
