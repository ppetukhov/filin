using System.Globalization;
using System.Text;

namespace Filin.Generators;

/// <summary>
/// Validates event type names used by <c>[EventType]</c> and <c>[QueryEventTypes]</c>.
/// </summary>
static class EventTypeNameValidation
{
    internal static bool IsValidName(string? name)
    {
        if (name is null ||
            name.Length == 0 ||
            char.IsWhiteSpace(name[0]) ||
            char.IsWhiteSpace(name[name.Length - 1]))
        {
            return false;
        }

        var hasNonWhitespace = false;

        foreach (var character in name)
        {
            if (!IsAllowedCharacter(character))
            {
                return false;
            }

            if (!char.IsWhiteSpace(character))
            {
                hasNonWhitespace = true;
            }
        }

        return hasNonWhitespace;
    }

    internal static bool IsValidEventTypeName(string? name, bool versionSpecified)
    {
        if (!IsValidName(name))
        {
            return false;
        }

        return versionSpecified || !HasVersionSuffix(name);
    }

    internal static bool HasVersionSuffix(string? name)
    {
        if (name is null || name.Length < 2)
        {
            return false;
        }

        var index = name.Length;

        while (index > 0 && IsAsciiDigit(name[index - 1]))
        {
            index--;
        }

        return index < name.Length &&
            index > 0 &&
            name[index - 1] == '@';
    }

    internal static bool TryParseVersionSuffix(
        string? name,
        out string baseName,
        out string versionText,
        out uint version)
    {
        baseName = string.Empty;
        versionText = string.Empty;
        version = 0;

        if (name is null || name.Length < 2)
        {
            return false;
        }

        var index = name.Length;

        while (index > 0 && IsAsciiDigit(name[index - 1]))
        {
            index--;
        }

        if (index == name.Length || index == 0 || name[index - 1] != '@')
        {
            return false;
        }

        var parsedVersionText = name.Substring(index);

        if (!uint.TryParse(parsedVersionText, NumberStyles.None, CultureInfo.InvariantCulture, out var parsedVersion))
        {
            return false;
        }

        baseName = name.Substring(0, index - 1);
        versionText = parsedVersionText;
        version = parsedVersion;

        return true;
    }

    internal static string GetCanonicalName(string eventTypeName, uint version) =>
        version == 0
            ? eventTypeName
            : eventTypeName + Constants.EventTypeVersionSeparator + version.ToString(CultureInfo.InvariantCulture);

    internal static string SanitizeEventTypeName(string? name)
    {
        if (name is null || name.Length == 0)
        {
            return string.Empty;
        }

        StringBuilder? builder = null;

        for (var index = 0; index < name.Length; index++)
        {
            var character = name[index];

            if (IsAllowedCharacter(character))
            {
                builder?.Append(character);
                continue;
            }

            if (builder is null)
            {
                builder = new StringBuilder(name.Length);
                builder.Append(name, 0, index);
            }
        }

        var sanitized = builder is null ? name : builder.ToString();
        var start = 0;
        var end = sanitized.Length - 1;

        while (start <= end && char.IsWhiteSpace(sanitized[start]))
        {
            start++;
        }

        while (end >= start && char.IsWhiteSpace(sanitized[end]))
        {
            end--;
        }

        return start > end ? string.Empty : sanitized.Substring(start, end - start + 1);
    }

    static bool IsAllowedCharacter(char character)
    {
        if (char.IsControl(character))
        {
            return false;
        }

        var category = char.GetUnicodeCategory(character);

        if (category == UnicodeCategory.Format)
        {
            return false;
        }

        return !char.IsWhiteSpace(character) || category == UnicodeCategory.SpaceSeparator;
    }

    static bool IsAsciiDigit(char character) => character is >= '0' and <= '9';
}
