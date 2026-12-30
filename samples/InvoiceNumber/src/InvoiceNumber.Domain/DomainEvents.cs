using Filin;

namespace InvoiceNumber;

public static partial class DomainEvents
{
    public static partial class V1
    {
        [EventType("InvoiceCreated")]
        public sealed record InvoiceCreated(
            [EventTag("invoiceNumber")] int InvoiceNumber,
            string Data);
    }
}
