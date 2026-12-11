using Filin;

using InvoiceNumber.ReadModels;

namespace InvoiceNumber.UseCases;

/// <summary>
/// Query to retrieve all issued invoices.
/// </summary>
public sealed record GetAllInvoices : IQuery<InvoicesView>
{
    /// <inheritdoc/>
    public Tags GetTags() => [];
}
