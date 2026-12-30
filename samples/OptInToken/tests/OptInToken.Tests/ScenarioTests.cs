using Filin;

using static OptInToken.DomainEvents;

namespace OptInToken.Tests;

public sealed class ScenarioTests
{
    const string Email = "john.doe@example.com";
    static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-01-01T12:00:00Z");

    [Fact]
    public void Initiate_sign_up()
    {
        var result = InitiateSignUpDecider.Decide(
            new InitiateSignUp(Email, "444444", "John Doe", Now),
            new OptInState());

        Assert.True(result.IsSuccess);
        var evt = Assert.IsType<V1.SignUpInitiated>(result[0].Payload);
        Assert.Equal("444444", evt.Otp);
        Assert.Equal(Now.AddMinutes(60), evt.ExpiresAt);
    }

    [Fact]
    public void Confirm_sign_up_for_non_existing_otp()
    {
        var result = ConfirmSignUpDecider.Decide(
            new ConfirmSignUp(Email, "000000", Now),
            new OptInState());

        Assert.True(result.IsFailure);
        Assert.Equal("NO_PENDING_SIGNUP", result.Error.Code);
    }

    [Fact]
    public void Confirm_sign_up_for_otp_assigned_to_different_email_address()
    {
        var state = BuildState(new V1.SignUpInitiated(Email, "111111", "John Doe", Now.AddHours(1)));

        var result = ConfirmSignUpDecider.Decide(
            new ConfirmSignUp("jane.doe@example.com", "111111", Now),
            state);

        Assert.True(result.IsFailure);
        Assert.Equal("NO_PENDING_SIGNUP", result.Error.Code);
    }

    [Fact]
    public void Confirm_sign_up_for_already_used_otp()
    {
        var state = BuildState(
            new V1.SignUpInitiated(Email, "222222", "John Doe", Now.AddHours(1)),
            new V1.SignUpConfirmed(Email, "222222", "John Doe"));

        var result = ConfirmSignUpDecider.Decide(new ConfirmSignUp(Email, "222222", Now), state);

        Assert.True(result.IsFailure);
        Assert.Equal("OTP_ALREADY_USED", result.Error.Code);
    }

    [Fact]
    public void Confirm_sign_up_for_valid_otp()
    {
        var state = BuildState(new V1.SignUpInitiated(Email, "444444", "John Doe", Now.AddHours(1)));

        var result = ConfirmSignUpDecider.Decide(
            new ConfirmSignUp(Email, "444444", Now.AddMinutes(59)),
            state);

        Assert.True(result.IsSuccess);
        var evt = Assert.IsType<V1.SignUpConfirmed>(result[0].Payload);
        Assert.Equal(("john.doe@example.com", "444444", "John Doe"), (evt.EmailAddress, evt.Otp, evt.Name));
    }

    [Fact]
    public void Confirm_sign_up_for_expired_otp()
    {
        var state = BuildState(new V1.SignUpInitiated(Email, "333333", "John Doe", Now.AddHours(1)));

        var result = ConfirmSignUpDecider.Decide(
            new ConfirmSignUp(Email, "333333", Now.AddHours(1)),
            state);

        Assert.True(result.IsFailure);
        Assert.Equal("OTP_EXPIRED", result.Error.Code);
    }

    static OptInState BuildState(params object[] events)
    {
        var state = new OptInState();

        foreach (var evt in events)
        {
            state = OptInStateProjector.Project(CreateSequenced(evt), state);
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
