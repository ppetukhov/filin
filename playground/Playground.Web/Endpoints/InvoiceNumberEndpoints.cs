using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

using Filin;

using InvoiceNumber.ReadModels;
using InvoiceNumber.UseCases;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

using Playground.Web.Extensions;

using static Microsoft.AspNetCore.Http.TypedResults;

namespace InvoiceNumber;

static class InvoiceNumberEndpoints
{
    public static IEndpointRouteBuilder MapInvoiceEndpoints(this IEndpointRouteBuilder builder)
    {
        var invoices = builder.MapGroup("/invoice-number/invoices")
            .WithTags("Invoice Number")
            .WithDescription("API for creating invoices with gapless, monotonic sequence numbers.");

        // GET /invoicing/invoices — List all invoices
        _ = invoices.MapGet("/", async Task<Ok<InvoicesView>> (
                IMediator mediator,
                CancellationToken ct) =>
        {
            var res = await mediator.QueryAsync<GetAllInvoices, InvoicesView>(new GetAllInvoices(), ct).ConfigureAwait(false);
            return Ok(res ?? new InvoicesView());
        })
        .WithName("GetAllInvoices")
        .WithSummary("Retrieve all issued invoices")
        .WithDescription("Returns the complete collection of all issued invoices across all sequence series.");

        // POST /invoice-number/invoices — Create invoice
        _ = invoices.MapPost("/", async Task<Results<CreatedAtRoute<InvoiceResponse>, ProblemHttpResult>> (
                [FromBody] CreateInvoiceRequest req,
                IMediator mediator,
                CancellationToken ct) =>
        {
            var invoiceId = req.InvoiceId ?? new InvoiceId($"inv-{Guid.NewGuid():N}");
            var command = new CreateInvoice(invoiceId, req.SeriesId, req.CustomerName, req.Amount);

            var result = await mediator.ExecuteAsync<CreateInvoice, CreateInvoiceState>(command, ct).ConfigureAwait(false);

            if (!result.IsSuccess)
            {
                return Problem(result.Error);
            }

            var allocatedNumber = result.State.CurrentMaxNumber;
            var response = new InvoiceResponse(
                invoiceId,
                req.SeriesId,
                allocatedNumber,
                $"{req.SeriesId.Value}-{allocatedNumber:D6}",
                req.CustomerName,
                req.Amount);

            return CreatedAtRoute(response, "GetInvoiceById", new { invoiceId = invoiceId.Value });
        })
        .WithName("CreateInvoice")
        .WithSummary("Issue a new invoice with an automatically allocated gapless sequence number")
        .WithDescription("Issues a new invoice. Filin DCB ensures monotonic sequence allocation without gaps.");

        // GET /invoice-number/invoices/{invoiceId}
        _ = invoices.MapGet("/{invoiceId}", async Task<Results<Ok<InvoiceView>, NotFound>> (
                [Description("Unique identifier of the invoice")] InvoiceId invoiceId,
                IMediator mediator,
                CancellationToken ct) =>
        {
            var res = await mediator.QueryAsync<GetInvoiceById, InvoiceView>(new GetInvoiceById(invoiceId), ct).ConfigureAwait(false);
            return res is not null ? Ok(res) : NotFound();
        })
        .WithName("GetInvoiceById")
        .WithSummary("Retrieve details for a specific invoice")
        .WithDescription("Returns detail for an invoice by its unique identifier.");

        return builder;
    }

    static ProblemHttpResult Problem(DomainRuleError err) => err.Problem("invoice-number");
}

#pragma warning disable CA1515 // Consider making public types internal

/// <summary>
/// Request payload for issuing a new invoice.
/// </summary>
/// <param name="InvoiceId">Optional client-supplied InvoiceId. Auto-generated if omitted.</param>
/// <param name="SeriesId">Target sequence series identifier (e.g., 'series-2026-US').</param>
/// <param name="CustomerName">Name of the customer being billed.</param>
/// <param name="Amount">Total monetary amount for the invoice.</param>
public sealed record CreateInvoiceRequest(
    InvoiceId? InvoiceId,
    [Required] SeriesId SeriesId,
    [Required] string CustomerName,
    [Required] decimal Amount);

/// <summary>
/// Response payload representing an issued invoice.
/// </summary>
/// <param name="InvoiceId">Unique identifier of the invoice.</param>
/// <param name="SeriesId">Sequence series identifier.</param>
/// <param name="Number">Allocated sequential number within the series.</param>
/// <param name="FormattedNumber">Human-readable formatted invoice number (e.g., 'series-2026-US-000001').</param>
/// <param name="CustomerName">Name of the customer billed.</param>
/// <param name="Amount">Total monetary amount.</param>
public sealed record InvoiceResponse(
    InvoiceId InvoiceId,
    SeriesId SeriesId,
    int Number,
    string FormattedNumber,
    string CustomerName,
    decimal Amount);

#pragma warning restore CA1515 // Consider making public types internal
