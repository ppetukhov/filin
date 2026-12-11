using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Security.Cryptography;

using Filin;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

using OptInToken.ReadModels;
using OptInToken.UseCases;

using Playground.Web.Extensions;

using static Microsoft.AspNetCore.Http.TypedResults;

namespace OptInToken;

static class OptInTokenEndpoints
{
    /// <summary>
    /// Maps all Opt-In Token API endpoints.
    /// </summary>
    /// <param name="builder">The endpoint route builder.</param>
    /// <returns>The updated route builder.</returns>
    public static IEndpointRouteBuilder MapOptInTokenEndpoints(this IEndpointRouteBuilder builder)
    {
        var group = builder.MapGroup("opt-in-token")
            .WithTags("Opt-In Token");

        var signUps = group.MapGroup("sign-ups")
            .WithTags("Opt-In Token - Sign Ups");

        // POST /opt-in-token/sign-ups — Initiate double opt-in sign-up
        _ = signUps.MapPost("/", async Task<Results<CreatedAtRoute<InitiateSignUpResponse>, ProblemHttpResult>> (
                [FromBody] InitiateSignUpRequest req,
                IMediator mediator,
                TimeProvider timeProvider,
                CancellationToken ct) =>
        {
            var email = req.EmailAddress;
            var otp = req.Otp ?? new Otp(RandomNumberGenerator.GetInt32(100000, 999999).ToString(CultureInfo.InvariantCulture));
            var now = timeProvider.GetUtcNow();
            var expiresAt = req.ValidityMinutes.HasValue ? now.AddMinutes(req.ValidityMinutes.Value) : now.AddMinutes(60);

            var command = new InitiateSignUp(email, otp, req.Name, expiresAt, now);
            var result = await mediator.ExecuteAsync<InitiateSignUp, OptInState>(command, ct).ConfigureAwait(false);

            if (!result.IsSuccess)
            {
                return Problem(result.Error);
            }

            var response = new InitiateSignUpResponse(email, otp, req.Name, expiresAt, now);
            return CreatedAtRoute(response, "GetOptInByEmailAndOtp", new { emailAddress = email.Value, otp = otp.Value });
        })
        .WithName("InitiateSignUp")
        .WithSummary("Initiate double opt-in sign-up process")
        .WithDescription("Generates an OTP code and initiates sign-up verification. Returns 201 upon success.");

        // POST /opt-in-token/sign-ups/confirm — Confirm sign-up using OTP code
        _ = signUps.MapPost("/confirm", async Task<Results<Ok<ConfirmSignUpResponse>, ProblemHttpResult>> (
                [FromBody] ConfirmSignUpRequest req,
                IMediator mediator,
                TimeProvider timeProvider,
                CancellationToken ct) =>
        {
            var now = timeProvider.GetUtcNow();
            var command = new ConfirmSignUp(req.EmailAddress, req.Otp, now);
            var result = await mediator.ExecuteAsync<ConfirmSignUp, OptInState>(command, ct).ConfigureAwait(false);

            return result.IsSuccess
                ? Ok(new ConfirmSignUpResponse(req.EmailAddress, req.Otp, true, now))
                : Problem(result.Error);
        })
        .WithName("ConfirmSignUp")
        .WithSummary("Confirm double opt-in sign-up with OTP code")
        .WithDescription("Validates the OTP code, verifies expiration limits, and confirms the account sign-up.");

        // GET /opt-in-token/sign-ups/{emailAddress}/{otp} — Get specific opt-in registration
        _ = signUps.MapGet("/{emailAddress}/{otp}", async Task<Results<Ok<OptInView>, NotFound>> (
                [Description("User email address")] EmailAddress emailAddress,
                [Description("One-time password code")] Otp otp,
                IMediator mediator,
                CancellationToken ct) =>
        {
            var res = await mediator.QueryAsync<GetOptIn, OptInView>(new(emailAddress, otp), ct).ConfigureAwait(false);
            return res is not null ? Ok(res) : NotFound();
        })
        .WithName("GetOptInByEmailAndOtp")
        .WithSummary("Retrieve sign-up status by email address and OTP code")
        .WithDescription("Returns detailed status for a pending or confirmed opt-in registration.");

        // GET /opt-in-token/sign-ups — List all opt-in registrations
        _ = signUps.MapGet("/", async Task<Ok<OptInsView>> (
                IMediator mediator,
                CancellationToken ct) =>
        {
            var res = await mediator.QueryAsync<GetAllOptIns, OptInsView>(new(), ct).ConfigureAwait(false);
            return Ok(res ?? new());
        })
        .WithName("GetAllOptIns")
        .WithSummary("Retrieve all opt-in registrations")
        .WithDescription("Returns a collection of all opt-in records in the system.");

        return builder;
    }

    static ProblemHttpResult Problem(DomainRuleError err) => err.Problem("opt-in-token");
}

#pragma warning disable CA1515 // Consider making public types internal

/// <summary>
/// Request payload for initiating a double opt-in sign-up request.
/// </summary>
/// <param name="EmailAddress">Target user email address.</param>
/// <param name="Name">Display name of the user.</param>
/// <param name="Otp">Optional custom OTP token. Auto-generated if omitted.</param>
/// <param name="ValidityMinutes">Optional OTP expiration duration in minutes (default: 60 minutes).</param>
public sealed record InitiateSignUpRequest(
    EmailAddress EmailAddress,
    string Name,
    Otp? Otp,
    [Range(1, 1440)] int? ValidityMinutes);

/// <summary>
/// Request payload for confirming an active sign-up request.
/// </summary>
/// <param name="EmailAddress">Target user email address.</param>
/// <param name="Otp">Received OTP code.</param>
public sealed record ConfirmSignUpRequest(
    EmailAddress EmailAddress,
    Otp Otp);

/// <summary>
/// Response payload for a newly initiated sign-up request.
/// </summary>
/// <param name="EmailAddress">Target user email address.</param>
/// <param name="Otp">Generated OTP code.</param>
/// <param name="Name">Display name of the user.</param>
/// <param name="ExpiresAt">Expiration timestamp of the OTP.</param>
/// <param name="InitiatedAt">Timestamp when the process was initiated.</param>
public sealed record InitiateSignUpResponse(
    EmailAddress EmailAddress,
    Otp Otp,
    string Name,
    DateTimeOffset? ExpiresAt,
    DateTimeOffset InitiatedAt);

/// <summary>
/// Response payload for a confirmed sign-up request.
/// </summary>
/// <param name="EmailAddress">Verified user email address.</param>
/// <param name="Otp">Confirmed OTP code.</param>
/// <param name="IsConfirmed"><c>true</c> if confirmation succeeded.</param>
/// <param name="ConfirmedAt">Timestamp when confirmation occurred.</param>
public sealed record ConfirmSignUpResponse(
    EmailAddress EmailAddress,
    Otp Otp,
    bool IsConfirmed,
    DateTimeOffset ConfirmedAt);

#pragma warning disable CA1515 // Consider making public types internal
