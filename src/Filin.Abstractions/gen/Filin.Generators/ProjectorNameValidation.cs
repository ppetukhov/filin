namespace Filin.Generators;

/// <summary>
/// Validates projector names used by <c>[ProjectorId]</c>.
/// </summary>
static class ProjectorNameValidation
{
    internal static bool IsValidProjectorName(string? name, bool versionSpecified) =>
        EventTypeNameValidation.IsValidName(name) &&
        (versionSpecified || !EventTypeNameValidation.HasVersionSuffix(name));

    internal static string SanitizeProjectorName(string? name) =>
        EventTypeNameValidation.SanitizeEventTypeName(name);
}
