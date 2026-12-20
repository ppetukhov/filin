using Filin;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

using Playground.Web.Extensions;

using UniqueUsername.ReadModels;
using UniqueUsername.UseCases;

using static Microsoft.AspNetCore.Http.TypedResults;

namespace UniqueUsername;

static class UniqueUsernameEndpoints
{
    public static IEndpointRouteBuilder MapUniqueUsernameEndpoints(this IEndpointRouteBuilder builder)
    {
        var rb = builder.MapGroup("unique-username").WithTags("Unique Username");

        var accounts = rb.MapGroup("accounts");

        _ = accounts.MapGet("/", async (
                IMediator mediator,
                CancellationToken ct) =>
                    {
                        var query = new GetAllAccounts();
                        var result = await mediator.QueryAsync<GetAllAccounts, AccountsView>(query, ct).ConfigureAwait(false);

                        return Ok(result ?? new AccountsView { Accounts = [] });
                    })
            .WithName("GetAllAccounts")
            .WithSummary("Get all accounts")
            .WithDescription("Returns the full collection of account view models. Returns an empty collection when no accounts exist.");

        _ = accounts.MapPost("/", async Task<Results<CreatedAtRoute, ProblemHttpResult>> (
                [FromBody] RegisterAccountRequest request,
                IMediator mediator,
                TimeProvider timeProvider,
                CancellationToken cancellationToken) =>
            {
                var now = timeProvider.GetUtcNow();
                var command = new RegisterAccount(request.Username, now);
                var result = await mediator.ExecuteAsync<RegisterAccount, UsernameState>(command, cancellationToken)
                            .ConfigureAwait(false);

                return result.IsSuccess
                    ? CreatedAtRoute("GetAccountByUsername", new { username = request.Username.Value })
                    : Problem(result.Error);
            })
            .WithName("RegisterAccount")
            .WithSummary("Register a new account")
            .WithDescription("Creates a new account identified by its username and claims the normalized username." +
                " Returns 422 when the username is already taken or still within its retention period.");

        _ = accounts.MapGet("/{username}", async Task<Results<Ok<AccountView>, NotFound>> (
                string username,
                IMediator mediator,
                CancellationToken ct) =>
            {
                var result = await mediator.QueryAsync<GetAccountByUsername, AccountView>(
                    new GetAccountByUsername(Username.Create(username)), ct).ConfigureAwait(false);

                return result is null ? NotFound() : Ok(result);
            })
            .WithName("GetAccountByUsername")
            .WithSummary("Retrieves a single account by its username.")
            .WithDescription("Returns the account view model, or 404 when the account does not exist.");

        _ = accounts.MapPatch("/{username}", async Task<Results<NoContent, ProblemHttpResult>> (
                string username,
                [FromBody] ChangeUsernameRequest req,
                IMediator mediator,
                TimeProvider timeProvider,
                CancellationToken cancellationToken) =>
            {
                var now = timeProvider.GetUtcNow();
                var command = new ChangeUsername(new Username(username), req.Username, now);
                var result = await mediator.ExecuteAsync<ChangeUsername, UsernameChangeState>(command, cancellationToken)
                                .ConfigureAwait(false);

                return result.IsSuccess
                    ? NoContent()
                    : Problem(result.Error);
            })
            .WithName("ChangeUsername")
            .WithSummary("Change an account's username")
            .WithDescription("Releases the current username and claims the new one. Returns 404 when the account does not exist, and" +
                " 422 when the new username is already taken or still within its retention period.");

        _ = accounts.MapDelete("/{username}", async Task<Results<NoContent, ProblemHttpResult>> (
                string username,
                IMediator mediator,
                CancellationToken ct) =>
            {
                var command = new CloseAccount(new Username(username));
                var result = await mediator.ExecuteAsync<CloseAccount, AccountState>(command, ct).ConfigureAwait(false);

                return result.IsSuccess
                    ? NoContent()
                    : Problem(result.Error);
            })
            .WithName("CloseAccount")
            .WithSummary("Close an account")
            .WithDescription("Marks the account as closed and releases its username. Returns 422 when the account does not exist.");

        return builder;
    }

    static ProblemHttpResult Problem(DomainRuleError err) => err.Problem("unique-username");
}

#pragma warning disable CA1515 // Consider making public types internal

/// <summary>
/// Request payload for registering a new account.
/// </summary>
/// <param name="Username">The desired unique username for the account.</param>
public sealed record RegisterAccountRequest(Username Username);

/// <summary>
/// Request payload for updating the username of an existing account.
/// </summary>
/// <param name="Username">The new unique username to set for the account.</param>
public sealed record ChangeUsernameRequest(Username Username);

#pragma warning restore CA1515 // Consider making public types internal
