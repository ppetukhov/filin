using Filin;

using static BikeRental.DomainEvents;

namespace BikeRental.Tests;

public sealed class ScenarioTests
{
    [Fact]
    public void Send_a_rented_bike_to_repair()
    {
        var state = BuildBikeState(new V1.BikeAddedToFleet("b1"), new V1.BikeRented("b1", "m1"));

        var result = SendBikeToRepairDecider.Decide(new SendBikeToRepair("b1"), state);

        Assert.True(result.IsFailure);
        Assert.Equal("BIKE_NOT_AVAILABLE", result.Error.Code);
    }

    [Fact]
    public void Rent_an_available_bike()
    {
        var state = BuildRentalState(new V1.BikeAddedToFleet("b1"));

        var result = RentBikeDecider.Decide(new RentBike("b1", "m1"), state);

        Assert.True(result.IsSuccess);
        var evt = Assert.IsType<V1.BikeRented>(result[0].Payload);
        Assert.Equal(("b1", "m1"), (evt.BikeId, evt.MemberId));
    }

    [Fact]
    public void Rent_a_bike_that_is_rented()
    {
        var state = BuildRentalState(new V1.BikeAddedToFleet("b1"), new V1.BikeRented("b1", "m2"));

        var result = RentBikeDecider.Decide(new RentBike("b1", "m1"), state);

        Assert.True(result.IsFailure);
        Assert.Equal("BIKE_NOT_AVAILABLE", result.Error.Code);
    }

    [Fact]
    public void Rent_a_bike_that_is_in_repair()
    {
        var state = BuildRentalState(new V1.BikeAddedToFleet("b1"), new V1.BikeSentToRepair("b1"));

        var result = RentBikeDecider.Decide(new RentBike("b1", "m1"), state);

        Assert.True(result.IsFailure);
        Assert.Equal("BIKE_NOT_AVAILABLE", result.Error.Code);
    }

    [Fact]
    public void Rent_a_repaired_bike()
    {
        var state = BuildRentalState(
            new V1.BikeAddedToFleet("b1"),
            new V1.BikeSentToRepair("b1"),
            new V1.BikeRepaired("b1"));

        var result = RentBikeDecider.Decide(new RentBike("b1", "m1"), state);

        Assert.True(result.IsSuccess);
        Assert.IsType<V1.BikeRented>(result[0].Payload);
    }

    [Fact]
    public void Rent_a_third_bike()
    {
        var state = BuildRentalState(
            new V1.BikeAddedToFleet("b1"),
            new V1.BikeAddedToFleet("b2"),
            new V1.BikeAddedToFleet("b3"),
            new V1.BikeRented("b1", "m1"),
            new V1.BikeRented("b2", "m1"));

        var result = RentBikeDecider.Decide(new RentBike("b3", "m1"), state);

        Assert.True(result.IsFailure);
        Assert.Equal("MEMBER_RENTAL_LIMIT_REACHED", result.Error.Code);
    }

    [Fact]
    public void Rent_a_bike_after_returning_one()
    {
        var state = BuildRentalState(
            new V1.BikeAddedToFleet("b1"),
            new V1.BikeAddedToFleet("b2"),
            new V1.BikeAddedToFleet("b3"),
            new V1.BikeRented("b1", "m1"),
            new V1.BikeRented("b2", "m1"),
            new V1.BikeReturned("b1", "m1"));

        var result = RentBikeDecider.Decide(new RentBike("b3", "m1"), state);

        Assert.True(result.IsSuccess);
        Assert.IsType<V1.BikeRented>(result[0].Payload);
    }

    [Fact]
    public void Return_a_bike_rented_by_another_member()
    {
        var state = BuildRentalState(new V1.BikeAddedToFleet("b1"), new V1.BikeRented("b1", "m2"));

        var result = ReturnBikeDecider.Decide(new ReturnBike("b1", "m1", Damaged: false), state);

        Assert.True(result.IsFailure);
        Assert.Equal("BIKE_RENTED_BY_ANOTHER_MEMBER", result.Error.Code);
    }

    [Fact]
    public void Return_a_rented_bike()
    {
        var state = BuildRentalState(new V1.BikeAddedToFleet("b1"), new V1.BikeRented("b1", "m1"));

        var result = ReturnBikeDecider.Decide(new ReturnBike("b1", "m1", Damaged: false), state);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.Count);
        Assert.IsType<V1.BikeReturned>(result[0].Payload);
    }

    [Fact]
    public void Return_a_damaged_bike()
    {
        var state = BuildRentalState(new V1.BikeAddedToFleet("b1"), new V1.BikeRented("b1", "m1"));

        var result = ReturnBikeDecider.Decide(new ReturnBike("b1", "m1", Damaged: true), state);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Count);
        Assert.IsType<V1.BikeReturned>(result[0].Payload);
        Assert.IsType<V1.BikeSentToRepair>(result[1].Payload);
    }

    static BikeState BuildBikeState(params object[] events)
    {
        var state = new BikeState();

        foreach (var evt in events)
        {
            state = BikeStateProjector.Project(CreateSequenced(evt), state);
        }

        return state;
    }

    static RentalState BuildRentalState(params object[] events)
    {
        var state = new RentalState();

        foreach (var evt in events)
        {
            state = RentalStateProjector.Project(CreateSequenced(evt), state);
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
