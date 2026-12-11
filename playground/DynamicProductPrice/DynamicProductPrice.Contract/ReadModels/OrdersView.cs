using System.Collections.Immutable;

namespace DynamicProductPrice.ReadModels;

/// <summary>
/// Read model representing all placed orders.
/// </summary>
public sealed record OrdersView
{
    /// <summary>
    /// Gets the immutable collection of all placed order views.
    /// </summary>
    public ImmutableArray<OrderView> Orders { get; init; } = [];
}
