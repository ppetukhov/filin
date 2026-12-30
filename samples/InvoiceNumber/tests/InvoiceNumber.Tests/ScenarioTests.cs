using Filin;

using static InvoiceNumber.DomainEvents;

namespace InvoiceNumber.Tests;

public sealed class ScenarioTests
{
    [Fact]
    public void Create_first_invoice()
    {
        var state = new CreateInvoiceState();

        var result = CreateInvoiceDecider.Decide(new CreateInvoice("first"), state);

        Assert.True(result.IsSuccess);
        var invoice = Assert.IsType<V1.InvoiceCreated>(result[0].Payload);
        Assert.Equal(1, invoice.InvoiceNumber);
        Assert.Equal("first", invoice.Data);
    }

    [Fact]
    public void Create_second_invoice()
    {
        var state = NextInvoiceNumberProjector.Project(CreateSequenced(new V1.InvoiceCreated(1, "first")));

        var result = CreateInvoiceDecider.Decide(new CreateInvoice("second"), state);

        Assert.True(result.IsSuccess);
        var invoice = Assert.IsType<V1.InvoiceCreated>(result[0].Payload);
        Assert.Equal(2, invoice.InvoiceNumber);
        Assert.Equal("second", invoice.Data);
    }

    [Fact]
    public void Projector_advances_the_next_number()
    {
        var state = new CreateInvoiceState();

        state = NextInvoiceNumberProjector.Project(CreateSequenced(new V1.InvoiceCreated(1, "first")), state);
        state = NextInvoiceNumberProjector.Project(CreateSequenced(new V1.InvoiceCreated(2, "second")), state);

        Assert.Equal(3, state.NextNumber);
    }

    static DcbEventSequenced CreateSequenced(object payload) => new(
        new EventPosition(1),
        DateTimeOffset.UtcNow,
        new DcbEvent
        {
            EventType = new EventType(payload.GetType().Name),
            Payload = payload
        });
}
