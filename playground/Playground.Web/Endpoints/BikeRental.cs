using System.ComponentModel.DataAnnotations;

using BikeRental.ReadModels;
using BikeRental.UseCases;

using Filin;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

using Playground.Web;

using static Microsoft.AspNetCore.Http.TypedResults;

namespace BikeRental.Endpoints;

static class BikeRental
{
    public static void MapBikeRentalEndpoints(this IEndpointRouteBuilder app)
    {
        var root = app.MapGroup("bike-rental").WithTags("Bike Rental");
        var bikes = root.MapGroup("bikes");
        var bike = bikes.MapGroup("{bikeId}");
        var members = root.MapGroup("members");

        // GET /bike-rental/bikes — Список всех велосипедов
        _ = bikes.MapGet("/", async Task<Ok<BikesView>> (
                IMediator mediator, CancellationToken ct) =>
        {
            var res = await mediator.QueryAsync<GetAllBikes, BikesView>(new GetAllBikes(), ct).ConfigureAwait(false);
            return Ok(res ?? new BikesView());
        })
            .WithName("GetAllBikes")
            .WithSummary("Get all bikes in fleet");

        // POST /bike-rental/bikes — Добавление велосипеда в парк (201 Created + CreatedAtRoute)
        _ = bikes.MapPost("/", async Task<Results<CreatedAtRoute<BikeResponse>, ProblemHttpResult>> (
                [FromBody] AddBikeRequest req,
                IMediator mediator,
                CancellationToken ct) =>
        {
            var command = new AddBikeToFleet(req.BikeId);
            var result = await mediator.ExecuteAsync<AddBikeToFleet, BikeStatusState>(command, ct).ConfigureAwait(false);

            return result.IsSuccess
                ? CreatedAtRoute(
                    new BikeResponse(req.BikeId, BikeStatus.Available, null),
                    "GetBikeById",
                    new { bikeId = req.BikeId.Value })
                : Problem(result.Error);
        })
            .WithName("AddBikeToFleet")
            .WithSummary("Add a new bike to the rental fleet");

        // GET /bike-rental/bikes/{bikeId} — Получение состояния велосипеда по ID
        _ = bike.MapGet("/", async Task<Results<Ok<BikeView>, NotFound>> (
                BikeId bikeId,
                IMediator mediator,
                CancellationToken ct) =>
        {
            var res = await mediator.QueryAsync<GetBike, BikeView>(new GetBike(bikeId), ct).ConfigureAwait(false);
            return res is null ? NotFound() : Ok(res);
        })
            .WithName("GetBikeById")
            .WithSummary("Get a bike by ID");

        // POST /bike-rental/bikes/{bikeId}/rent — Аренда велосипеда (201 Created + CreatedAtRoute)
        _ = bike.MapPost("/rent", async Task<Results<CreatedAtRoute<RentalResponse>, ProblemHttpResult>> (
                BikeId bikeId,
                [FromBody] RentBikeRequest req,
                IMediator mediator,
                CancellationToken ct) =>
        {
            var command = new RentBike(bikeId, req.MemberId);
            var result = await mediator.ExecuteAsync<RentBike, RentBikeState>(command, ct).ConfigureAwait(false);

            return result.IsSuccess
                ? CreatedAtRoute(
                    new RentalResponse(bikeId, req.MemberId, DateTimeOffset.UtcNow),
                    "GetMemberRentals",
                    new { memberId = req.MemberId.Value })
                : Problem(result.Error);
        })
            .WithName("RentBike")
            .WithSummary("Rent an available bike");

        // POST /bike-rental/bikes/{bikeId}/return — Возврат велосипеда (200 OK + учет повреждений)
        _ = bike.MapPost("/return", async Task<Results<Ok<ReturnResponse>, ProblemHttpResult>> (
                BikeId bikeId,
                [FromBody] ReturnBikeRequest req,
                IMediator mediator,
                CancellationToken ct) =>
        {
            var command = new ReturnBike(bikeId, req.MemberId, req.Damaged);
            var result = await mediator.ExecuteAsync<ReturnBike, ReturnBikeState>(command, ct).ConfigureAwait(false);

            return result.IsSuccess
                ? Ok(new ReturnResponse(bikeId, req.MemberId, req.Damaged, req.Damaged ? BikeStatus.InRepair : BikeStatus.Available))
                : Problem(result.Error);
        })
            .WithName("ReturnBike")
            .WithSummary("Return a rented bike (with optional damage report)");

        // POST /bike-rental/bikes/{bikeId}/send-to-repair — Отправка велосипеда в ремонт
        _ = bike.MapPost("/send-to-repair", async Task<Results<Ok, ProblemHttpResult>> (
                BikeId bikeId,
                IMediator mediator,
                CancellationToken ct) =>
        {
            var command = new SendBikeToRepair(bikeId);
            var result = await mediator.ExecuteAsync<SendBikeToRepair, BikeStatusState>(command, ct).ConfigureAwait(false);

            return result.IsSuccess ? Ok() : Problem(result.Error);
        })
            .WithName("SendBikeToRepair")
            .WithSummary("Send an available bike to repair");

        // POST /bike-rental/bikes/{bikeId}/repair — Завершение ремонта велосипеда
        _ = bike.MapPost("/repair", async Task<Results<Ok, ProblemHttpResult>> (
                BikeId bikeId,
                IMediator mediator,
                CancellationToken ct) =>
        {
            var command = new RepairBike(bikeId);
            var result = await mediator.ExecuteAsync<RepairBike, BikeStatusState>(command, ct).ConfigureAwait(false);

            return result.IsSuccess ? Ok() : Problem(result.Error);
        })
            .WithName("RepairBike")
            .WithSummary("Mark a bike as repaired");

        // GET /bike-rental/members/{memberId}/rentals — Получение списка активных аренд участника
        _ = members.MapGet("/{memberId}/rentals", async Task<Results<Ok<MemberRentalsView>, NotFound>> (
                MemberId memberId,
                IMediator mediator,
                CancellationToken ct) =>
        {
            var res = await mediator.QueryAsync<GetMemberRentals, MemberRentalsView>(new GetMemberRentals(memberId), ct).ConfigureAwait(false);
            return res is null ? NotFound() : Ok(res);
        })
            .WithName("GetMemberRentals")
            .WithSummary("Get active rentals for a member");
    }

    static ProblemHttpResult Problem(DomainRuleError err) => err.Problem("bike-rental");
}

#pragma warning disable CA1515 // Consider making public types internal

/// <summary>Request payload for adding a bike to the fleet.</summary>
public sealed record AddBikeRequest([Required] BikeId BikeId);

/// <summary>Request payload for renting a bike.</summary>
public sealed record RentBikeRequest([Required] MemberId MemberId);

/// <summary>Request payload for returning a bike.</summary>
public sealed record ReturnBikeRequest([Required] MemberId MemberId, bool Damaged = false);

/// <summary>Response payload representing bike details.</summary>
public sealed record BikeResponse(BikeId BikeId, BikeStatus Status, MemberId? CurrentMemberId);

/// <summary>Response payload representing a created rental.</summary>
public sealed record RentalResponse(BikeId BikeId, MemberId MemberId, DateTimeOffset RentedAt);

/// <summary>Response payload representing a return confirmation.</summary>
public sealed record ReturnResponse(BikeId BikeId, MemberId MemberId, bool Damaged, BikeStatus Status);

#pragma warning restore CA1515 // Consider making public types internal
