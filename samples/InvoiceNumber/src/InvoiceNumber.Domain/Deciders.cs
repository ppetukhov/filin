using Filin;

using static InvoiceNumber.DomainEvents;

namespace InvoiceNumber;

[Decider]
sealed class CreateInvoiceDecider : IDecider<CreateInvoice, CreateInvoiceState>
{
    public static DecideResult Decide(CreateInvoice command) =>
        ToEvent(command, 1);

    public static DecideResult Decide(CreateInvoice command, CreateInvoiceState state) =>
        ToEvent(command, state.NextNumber);

    static DecideResult ToEvent(CreateInvoice command, int invoiceNumber) =>
        new V1.InvoiceCreated(invoiceNumber, command.Data).ToDcbEvent(command);
}
