using System.Collections.Immutable;

namespace DynamicProductPrice.ReadModels;

/// <summary>
/// Read model representing an individual order.
/// </summary>
public sealed record OrderView
{
    /// <summary>Gets the unique identifier of the order.</summary>
    public OrderId Id { get; init; }

    /// <summary>Gets the items contained in the order.</summary>
    public ImmutableArray<OrderedItemView> Items { get; init; } = [];

    /// <summary>Gets the total monetary amount of the order.</summary>
    public Money TotalAmount { get; init; }

    /// <summary>Gets the timestamp when the order was placed.</summary>
    public DateTimeOffset OrderedAt { get; init; }
}
