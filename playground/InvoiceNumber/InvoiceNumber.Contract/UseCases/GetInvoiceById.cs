using Filin;

using InvoiceNumber.ReadModels;

namespace InvoiceNumber.UseCases;

/// <summary>
/// Query to retrieve a single invoice by its identifier.
/// </summary>
public sealed partial record GetInvoiceById(
    [EventTag("invoice")] InvoiceId InvoiceId) : IQuery<InvoiceView>;
