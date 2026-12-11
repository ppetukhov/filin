using Filin;

namespace InvoiceNumber;

/// <summary>
/// Domain events for the Invoice Number domain.
/// </summary>
static partial class DomainEvents
{
    public static partial class V1
    {
        /// <summary>
        /// Emitted when a new invoice is generated with a sequential number.
        /// </summary>
        /// <param name="InvoiceId">The unique identifier of the invoice.</param>
        /// <param name="SeriesId">The sequence series identifier.</param>
        /// <param name="Number">The allocated sequential number within the series.</param>
        /// <param name="CustomerName">Name of the customer being billed.</param>
        /// <param name="Amount">Total monetary amount.</param>
        [EventType("InvoiceCreated")]
        public sealed record InvoiceCreated(
            [EventTag("invoice")] InvoiceId InvoiceId,
            [EventTag("series")] SeriesId SeriesId,
            int Number,
            string CustomerName,
            decimal Amount);
    }
}
