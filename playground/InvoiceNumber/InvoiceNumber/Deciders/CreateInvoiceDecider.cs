using Filin;

using InvoiceNumber.ReadModels;
using InvoiceNumber.UseCases;

using static InvoiceNumber.DomainEvents;

namespace InvoiceNumber.Deciders;

/// <summary>
/// Decider handling new invoice creation with gapless monotonic sequence allocation.
/// </summary>
[Decider]
sealed class CreateInvoiceDecider : IDecider<CreateInvoice, CreateInvoiceState>
{
    public static DecideResult Decide(CreateInvoice command)
    {
        if (command.Amount <= 0)
        {
            return DomainErrors.Invoice.InvalidAmount(command.Amount);
        }

        return new V1.InvoiceCreated(
            command.InvoiceId,
            command.SeriesId,
            1,
            command.CustomerName,
            command.Amount).ToDcbEvent(command);
    }

    public static DecideResult Decide(CreateInvoice command, CreateInvoiceState state)
    {
        if (state.HasInvoice(command.InvoiceId))
        {
            return DomainErrors.Invoice.AlreadyExists(command.InvoiceId);
        }

        if (command.Amount <= 0)
        {
            return DomainErrors.Invoice.InvalidAmount(command.Amount);
        }

        return new V1.InvoiceCreated(
            command.InvoiceId,
            command.SeriesId,
            state.NextNumber,
            command.CustomerName,
            command.Amount).ToDcbEvent(command);
    }
}
