using Microsoft.CodeAnalysis;

namespace Filin.Generators.Tests;

public sealed class DiagnosticFormattingTests
{
    [Fact]
    public void FormatQuotedList_FiltersEmptyValuesAndDeduplicates()
    {
        Assert.Equal("—", DiagnosticFormatting.FormatQuotedList([]));
        Assert.Equal("—", DiagnosticFormatting.FormatQuotedList(["", null!]));
        Assert.Equal("'first', 'second'", DiagnosticFormatting.FormatQuotedList(["first", "", "second", "first"]));
    }

    [Fact]
    public void FormatNumberList_DeduplicatesSortsAndFormatsEmptyList()
    {
        Assert.Equal("—", DiagnosticFormatting.FormatNumberList([]));
        Assert.Equal("1, 2, 3", DiagnosticFormatting.FormatNumberList([3, 1, 2, 3]));
    }

    [Fact]
    public void Locations_FiltersNullLocations()
    {
        var locations = DiagnosticFormatting.Locations([null, Location.None, null]);

        Assert.Single(locations);
        Assert.Equal(Location.None, locations[0]);
    }
}
