using Filin;

using static UniqueUsername.DomainEvents;

namespace UniqueUsername.Tests;

public sealed class ScenarioTests
{
    static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-01-10T12:00:00Z");

    [Fact]
    public void Register_account_with_claimed_username()
    {
        var state = BuildState(new V1.AccountRegistered("u1"));

        var result = RegisterAccountDecider.Decide(new RegisterAccount("u1", Now), state);

        Assert.True(result.IsFailure);
        Assert.Equal("USERNAME_ALREADY_TAKEN", result.Error.Code);
    }

    [Fact]
    public void Register_account_with_unused_username()
    {
        var result = RegisterAccountDecider.Decide(new RegisterAccount("u1", Now), new UsernameState());

        Assert.True(result.IsSuccess);
        Assert.IsType<V1.AccountRegistered>(result[0].Payload);
    }

    [Fact]
    public void Register_account_with_username_of_closed_account_after_retention_period()
    {
        var state = BuildState(
            new V1.AccountRegistered("u1"),
            new V1.AccountClosed("u1", DateTimeOffset.Parse("2026-01-01T12:00:00Z")));

        var result = RegisterAccountDecider.Decide(new RegisterAccount("u1", Now), state);

        Assert.True(result.IsSuccess);
        Assert.IsType<V1.AccountRegistered>(result[0].Payload);
    }

    [Fact]
    public void Register_username_of_closed_account_before_retention_period()
    {
        var state = BuildState(
            new V1.AccountRegistered("u1"),
            new V1.AccountClosed("u1", DateTimeOffset.Parse("2026-01-07T12:01:00Z")));

        var result = RegisterAccountDecider.Decide(new RegisterAccount("u1", Now), state);

        Assert.True(result.IsFailure);
        Assert.Equal("USERNAME_ALREADY_TAKEN", result.Error.Code);
    }

    [Fact]
    public void Register_username_of_closed_account_at_retention_boundary()
    {
        var state = BuildState(
            new V1.AccountRegistered("u1"),
            new V1.AccountClosed("u1", DateTimeOffset.Parse("2026-01-07T12:00:00Z")));

        var result = RegisterAccountDecider.Decide(new RegisterAccount("u1", Now), state);

        Assert.True(result.IsSuccess);
        Assert.IsType<V1.AccountRegistered>(result[0].Payload);
    }

    [Fact]
    public void Register_account_with_username_that_was_previously_used_and_then_changed()
    {
        var state = BuildState(
            new V1.AccountRegistered("u1"),
            new V1.UsernameChanged("u1", "u1changed", DateTimeOffset.Parse("2026-01-01T12:00:00Z")));

        var result = RegisterAccountDecider.Decide(new RegisterAccount("u1", Now), state);

        Assert.True(result.IsSuccess);
        Assert.IsType<V1.AccountRegistered>(result[0].Payload);
    }

    [Fact]
    public void Register_account_with_username_that_another_username_was_changed_to()
    {
        var state = BuildState(
            new V1.AccountRegistered("u1"),
            new V1.UsernameChanged("u1", "u1changed", DateTimeOffset.Parse("2026-01-01T12:00:00Z")));

        var result = RegisterAccountDecider.Decide(new RegisterAccount("u1changed", Now), state);

        Assert.True(result.IsFailure);
        Assert.Equal("USERNAME_ALREADY_TAKEN", result.Error.Code);
    }

    [Fact]
    public void Register_changed_username_before_retention_period()
    {
        var state = BuildState(
            new V1.AccountRegistered("u1"),
            new V1.UsernameChanged("u1", "u1changed", DateTimeOffset.Parse("2026-01-07T12:01:00Z")));

        var result = RegisterAccountDecider.Decide(new RegisterAccount("u1", Now), state);

        Assert.True(result.IsFailure);
        Assert.Equal("USERNAME_ALREADY_TAKEN", result.Error.Code);
    }

    [Fact]
    public void Close_account()
    {
        var state = BuildState(new V1.AccountRegistered("u1"));

        var result = CloseAccountDecider.Decide(new CloseAccount("u1", Now), state);

        Assert.True(result.IsSuccess);
        var evt = Assert.IsType<V1.AccountClosed>(result[0].Payload);
        Assert.Equal(Now, evt.ClosedAt);
    }

    [Fact]
    public void Close_an_account_that_is_already_closed()
    {
        var state = BuildState(
            new V1.AccountRegistered("u1"),
            new V1.AccountClosed("u1", Now.AddDays(-1)));

        var result = CloseAccountDecider.Decide(new CloseAccount("u1", Now), state);

        Assert.True(result.IsFailure);
        Assert.Equal("USERNAME_NOT_IN_USE", result.Error.Code);
    }

    [Fact]
    public void Change_username()
    {
        var state = BuildChangeState(new V1.AccountRegistered("u1"));

        var result = ChangeUsernameDecider.Decide(new ChangeUsername("u1", "u1changed", Now), state);

        Assert.True(result.IsSuccess);
        var evt = Assert.IsType<V1.UsernameChanged>(result[0].Payload);
        Assert.Equal(("u1", "u1changed", Now), (evt.OldUsername, evt.NewUsername, evt.ChangedAt));
    }

    [Fact]
    public void Change_username_to_a_claimed_username()
    {
        var state = BuildChangeState(
            new V1.AccountRegistered("u1"),
            new V1.AccountRegistered("u2"));

        var result = ChangeUsernameDecider.Decide(new ChangeUsername("u1", "u2", Now), state);

        Assert.True(result.IsFailure);
        Assert.Equal("USERNAME_ALREADY_TAKEN", result.Error.Code);
    }

    [Fact]
    public void Change_a_username_that_is_not_in_use()
    {
        var result = ChangeUsernameDecider.Decide(
            new ChangeUsername("u1", "u1changed", Now),
            new UsernameChangeState());

        Assert.True(result.IsFailure);
        Assert.Equal("USERNAME_NOT_IN_USE", result.Error.Code);
    }

    [Fact]
    public void Change_username_to_one_of_a_closed_account_before_retention_period()
    {
        var state = BuildChangeState(
            new V1.AccountRegistered("u1"),
            new V1.AccountRegistered("u2"),
            new V1.AccountClosed("u2", DateTimeOffset.Parse("2026-01-08T12:00:00Z")));

        var result = ChangeUsernameDecider.Decide(new ChangeUsername("u1", "u2", Now), state);

        Assert.True(result.IsFailure);
        Assert.Equal("USERNAME_ALREADY_TAKEN", result.Error.Code);
    }

    static UsernameState BuildState(params object[] events)
    {
        var state = new UsernameState();

        foreach (var evt in events)
        {
            state = UsernameStateProjector.Project(CreateSequenced(evt), state);
        }

        return state;
    }

    static UsernameChangeState BuildChangeState(params object[] events)
    {
        var state = new UsernameChangeState();

        foreach (var evt in events)
        {
            state = UsernameChangeStateProjector.Project(CreateSequenced(evt), state);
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
