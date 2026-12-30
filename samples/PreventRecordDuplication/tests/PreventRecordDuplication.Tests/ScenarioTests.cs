using Filin;

using static PreventRecordDuplication.DomainEvents;

namespace PreventRecordDuplication.Tests;

public sealed class ScenarioTests
{
    [Fact]
    public void Place_order_with_previously_used_idempotency_token()
    {
        var state = BuildState(new V1.OrderPlaced("o12345", "11111"));

        var result = PlaceOrderDecider.Decide(new PlaceOrder("o54321", "11111"), state);

        Assert.True(result.IsFailure);
        Assert.Equal("ORDER_ALREADY_PLACED", result.Error.Code);
    }

    [Fact]
    public void Place_order_with_new_idempotency_token()
    {
        var state = BuildState(new V1.OrderPlaced("o12345", "11111"));

        var result = PlaceOrderDecider.Decide(new PlaceOrder("o54321", "22222"), state);

        Assert.True(result.IsSuccess);
        var evt = Assert.IsType<V1.OrderPlaced>(result[0].Payload);
        Assert.Equal(("o54321", "22222"), (evt.OrderId, evt.IdempotencyToken));
    }

    static OrderPlacementState BuildState(params object[] events)
    {
        var state = new OrderPlacementState();

        foreach (var evt in events)
        {
            state = OrderPlacementStateProjector.Project(CreateSequenced(evt), state);
        }

        return state;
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
