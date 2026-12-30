using Filin;

namespace InvoiceNumber;

public sealed partial record CreateInvoice(string Data) : ICommand<CreateInvoiceState>;
