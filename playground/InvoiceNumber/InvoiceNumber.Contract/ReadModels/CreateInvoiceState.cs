using System.Collections.Immutable;

namespace InvoiceNumber.ReadModels;

/// <summary>
/// State record required to evaluate invoice creation and allocate the next sequential number without gaps.
/// </summary>
public sealed record CreateInvoiceState
{
    /// <summary>
    /// Gets the set of existing invoice identifiers projected within this boundary.
    /// </summary>
    public ImmutableHashSet<InvoiceId> ExistingInvoiceIds { get; init; } = [];

    /// <summary>Gets the current highest invoice number emitted within this series.</summary>
    public int CurrentMaxNumber { get; init; }

    /// <summary>
    /// Determines whether an invoice with the specified identifier already exists.
    /// </summary>
    /// <param name="invoiceId">The invoice identifier to check.</param>
    /// <returns><c>true</c> if the invoice exists; otherwise, <c>false</c>.</returns>
    public bool HasInvoice(InvoiceId invoiceId) => ExistingInvoiceIds.Contains(invoiceId);

    /// <summary>Calculates the next gapless sequence number (CurrentMaxNumber + 1).</summary>
    public int NextNumber => CurrentMaxNumber + 1;
}
