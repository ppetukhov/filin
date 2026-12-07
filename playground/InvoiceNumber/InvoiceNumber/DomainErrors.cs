using Filin;

namespace InvoiceNumber;

/// <summary>
/// Centralized factory for declaring strongly-typed business rule domain errors.
/// </summary>
public static class DomainErrors
{
    /// <summary>
    /// Domain errors related to invoice lifecycle and sequence enforcement.
    /// </summary>
    internal static class Invoice
    {
        /// <summary>Creates an error when an invoice identifier already exists.</summary>
        public static DecideResult AlreadyExists(InvoiceId invoiceId) =>
            ("INVOICE_ALREADY_EXISTS", $"Invoice '{invoiceId}' already exists.");

        /// <summary>Creates an error when an invalid invoice amount is specified.</summary>
        public static DecideResult InvalidAmount(decimal amount) =>
            ("INVALID_INVOICE_AMOUNT", $"Invoice amount '{amount}' must be greater than zero.");
    }
}
