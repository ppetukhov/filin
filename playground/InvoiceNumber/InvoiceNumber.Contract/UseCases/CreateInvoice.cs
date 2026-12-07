using Filin;

using InvoiceNumber.ReadModels;

namespace InvoiceNumber.UseCases;

/// <summary>
/// Command to create a new invoice with an automatically allocated, gapless sequential number.
/// </summary>
public sealed partial record CreateInvoice(
    [EventTag("invoice")] InvoiceId InvoiceId,
    [EventTag("series")] SeriesId SeriesId,
    string CustomerName,
    decimal Amount) : ICommand<CreateInvoiceState>;
