using Edu.ReadModels;
using Edu.UseCases;

using Filin;

using static Microsoft.AspNetCore.Http.TypedResults;

namespace Playground.Web.Edu;

static class EduEndpoints
{
    public static void MapEduEndpoints(this IEndpointRouteBuilder app)
    {
        var edu = app.MapGroup("edu");

        _ = edu.MapGroup("cources")
            .WithTags("Cources")
            .MapGet("/", async (IMediator mediator, CancellationToken cancellationToken) =>
            {
                var res = await mediator.QueryAsync<GetActiveCourses, ActiveCourses>(new GetActiveCourses(), cancellationToken).ConfigureAwait(false);

                return Ok(res ?? new ActiveCourses { Courses = [] });
            })
            .WithName("Get active cources");
    }
}
