using System.Collections.Immutable;

namespace InvoiceNumber.ReadModels;

/// <summary>
/// Read model containing all issued invoices.
/// </summary>
public sealed record InvoicesView
{
    /// <summary>Gets the collection of issued invoices.</summary>
    public ImmutableArray<InvoiceView> Invoices { get; init; } = [];
}
