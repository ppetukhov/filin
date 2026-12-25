using System.Collections.Immutable;

using Microsoft.CodeAnalysis;

namespace Filin.Generators;

static class DiagnosticFormatting
{
    const string EmptyValue = "—";

    internal static string FormatQuotedList(IEnumerable<string> values)
    {
        var items = values
            .Where(static value => !string.IsNullOrEmpty(value))
            .Distinct(StringComparer.Ordinal)
            .ToImmutableArray();

        return items.IsDefaultOrEmpty
            ? EmptyValue
            : string.Join(", ", items.Select(static value => "'" + value + "'"));
    }

    internal static string FormatNumberList(IEnumerable<int> values)
    {
        var items = values.Distinct().OrderBy(static value => value).ToImmutableArray();

        return items.IsDefaultOrEmpty
            ? EmptyValue
            : string.Join(", ", items.Select(static value => value.ToString(System.Globalization.CultureInfo.InvariantCulture)));
    }

    internal static ImmutableArray<Location> Locations(IEnumerable<Location?> locations) =>
        [.. locations
            .Where(static location => location is not null)
            .Select(static location => location!)];
}
