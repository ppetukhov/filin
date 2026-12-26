namespace Filin.Generators;

/// <summary>
/// Validates tag names used by <c>[EventTag]</c>, <c>[QueryTags]</c>, and
/// <c>[QueryTagParameters]</c>.
/// </summary>
static class TagNameValidation
{
    internal static bool IsValidTagName(string? name) =>
        EventTypeNameValidation.IsValidName(name) &&
        name![name.Length - 1] != Constants.TagSuffixSeparator;

    internal static string SanitizeTagName(string? name)
    {
        var sanitized = EventTypeNameValidation.SanitizeEventTypeName(name);
        var end = sanitized.Length;

        while (end > 0 &&
            (sanitized[end - 1] == Constants.TagSuffixSeparator || char.IsWhiteSpace(sanitized[end - 1])))
        {
            end--;
        }

        return end == sanitized.Length ? sanitized : sanitized.Substring(0, end);
    }
}
