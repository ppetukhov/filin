namespace PreventRecordDuplication.ReadModels;

/// <summary>
/// Read model representing an individual order details.
/// </summary>
public sealed record OrderView
{
    /// <summary>Gets the unique identifier of the order.</summary>
    public OrderId OrderId { get; init; }

    /// <summary>Gets the idempotency token used to place the order.</summary>
    public IdempotencyToken IdempotencyToken { get; init; }

    /// <summary>Gets the display name of the customer.</summary>
    public string CustomerName { get; init; } = string.Empty;
}
