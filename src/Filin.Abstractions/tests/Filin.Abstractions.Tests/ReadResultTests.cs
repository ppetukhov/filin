using Filin;
using Filin.Storage;

namespace Filin.Abstractions.Tests;

public sealed class ReadResultTests
{
    [Fact]
    public void Constructor_SetsEventsAndCheckpoint()
    {
        DcbEventSequenced[] events = [CreateEvent(1), CreateEvent(2)];
        var checkpoint = new EventPosition(5);

        var result = new ReadResult(events, checkpoint);

        Assert.Same(events, result.Events);
        Assert.Equal(checkpoint, result.Checkpoint);
    }

    [Fact]
    public void Deconstruct_ReturnsEventsAndCheckpoint()
    {
        DcbEventSequenced[] events = [CreateEvent(3)];
        var checkpoint = new EventPosition(4);
        var result = new ReadResult(events, checkpoint);

        var (resultEvents, resultCheckpoint) = result;

        Assert.Same(events, resultEvents);
        Assert.Equal(checkpoint, resultCheckpoint);
    }

    [Fact]
    public void Equality_SameEventsAndCheckpoint_ReturnsTrue()
    {
        DcbEventSequenced[] events = [CreateEvent(1)];
        var left = new ReadResult(events, new EventPosition(7));
        var right = new ReadResult(events, new EventPosition(7));

        Assert.Equal(left, right);
        Assert.True(left == right);
        Assert.False(left != right);
        Assert.Equal(left.GetHashCode(), right.GetHashCode());
    }

    [Fact]
    public void Equality_DifferentCheckpoint_ReturnsFalse()
    {
        DcbEventSequenced[] events = [CreateEvent(1)];
        var left = new ReadResult(events, new EventPosition(7));
        var right = new ReadResult(events, new EventPosition(8));

        Assert.NotEqual(left, right);
        Assert.False(left == right);
        Assert.True(left != right);
    }

    [Fact]
    public void Default_HasDefaultShapeAndDoesNotEqualEmptyResult()
    {
        var value = default(ReadResult);
        var empty = new ReadResult([], default);

        Assert.Null(value.Events);
        Assert.True(value.Checkpoint.IsDefault);
        Assert.NotEqual(value, empty);
    }

    static DcbEventSequenced CreateEvent(ulong position) => new(
        new EventPosition(position),
        DateTimeOffset.UnixEpoch,
        new DcbEvent
        {
            EventType = "TestEvent",
            Payload = new object(),
        });
}
