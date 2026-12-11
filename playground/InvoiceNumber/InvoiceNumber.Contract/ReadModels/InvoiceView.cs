namespace InvoiceNumber.ReadModels;

/// <summary>
/// Read model representing an individual invoice.
/// </summary>
public sealed record InvoiceView
{
    /// <summary>Gets the unique identifier of the invoice.</summary>
    public InvoiceId Id { get; init; }

    /// <summary>Gets the series identifier of the invoice.</summary>
    public SeriesId SeriesId { get; init; }

    /// <summary>Gets the sequential number within the series.</summary>
    public int Number { get; init; }

    /// <summary>Gets the formatted invoice number (e.g. 'series-2026-US-000001').</summary>
    public string FormattedNumber => $"{SeriesId.Value}-{Number:D6}";

    /// <summary>Gets the customer name.</summary>
    public string CustomerName { get; init; } = string.Empty;

    /// <summary>Gets the monetary amount.</summary>
    public decimal Amount { get; init; }
}
