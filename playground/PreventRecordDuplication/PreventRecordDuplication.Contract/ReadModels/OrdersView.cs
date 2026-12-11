using System.Collections.Immutable;

namespace PreventRecordDuplication.ReadModels;

/// <summary>
/// Read model collection representing all placed orders.
/// </summary>
public sealed record OrdersView
{
    /// <summary>Gets the collection of order views.</summary>
    public ImmutableArray<OrderView> Orders { get; init; } = [];
}
