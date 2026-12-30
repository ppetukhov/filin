namespace InvoiceNumber;

public sealed record CreateInvoiceState
{
    public int NextNumber { get; init; } = 1;
}
