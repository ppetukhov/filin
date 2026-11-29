using System.ComponentModel.DataAnnotations;

using Edu.ReadModels;
using Edu.UseCases;

using Filin;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

using static Microsoft.AspNetCore.Http.TypedResults;

namespace Playground.Web.Endpoints;

static class Edu
{
    public static void MapEduEndpoints(this IEndpointRouteBuilder app)
    {
        var edu = app.MapGroup("edu").WithTags("Edu");

        var cources = edu.MapGroup("cources").WithTags("Edu - Cources");

        _ = cources.MapGet("/", async (IMediator mediator, CancellationToken cancellationToken) =>
            {
                var res = await mediator.QueryAsync<GetActiveCourses, ActiveCourses>(new GetActiveCourses(), cancellationToken)
                            .ConfigureAwait(false);

                return Ok(res ?? new ActiveCourses { Courses = [] });
            })
            .WithName("GetActiveCourses")
            .WithSummary("Get active cources");

        _ = cources.MapPost("/", async Task<Results<CreatedAtRoute<Course>, ProblemHttpResult>>
            ([FromBody] CreateCourseRequest request, IMediator mediator, CancellationToken cancellationToken) =>
            {
                var id = Guid.NewGuid();
                var name = request.Name;
                var res = await mediator.ExecuteAsync<CreateCourse, CreateCourseState>(new CreateCourse(id, name), cancellationToken)
                            .ConfigureAwait(false);

                if (res.IsSuccess)
                {
                    return CreatedAtRoute(new Course(id, name), "GetCourse", new { id });
                }

                return Problem(res.Error);
            })
            .WithName("CreateCourse")
            .WithSummary("Create course");

        _ = cources.MapGet("/{id:guid}", async Task<Results<Ok<Course>, NotFound>>
            (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
            {
                var res = await mediator.QueryAsync<GetActiveCourses, ActiveCourses>(new GetActiveCourses(), cancellationToken)
                            .ConfigureAwait(false);

                if (res is not null && res.Courses.TryGetValue(id, out var name))
                {
                    return Ok(new Course(id, name));
                }

                return NotFound();
            })
            .WithName("GetCourse")
            .WithSummary("Get a course by ID");

        _ = cources.MapGet("/{id:guid}/students", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
            {
                var query = new GetCourseSubscriptions(id);
                var res = await mediator.QueryAsync<GetCourseSubscriptions, CourseSubscriptions>(query, cancellationToken)
                            .ConfigureAwait(false);

                return Ok(res ?? new CourseSubscriptions { CourseId = id, Students = [] });
            })
            .WithName("GetCourseStudents")
            .WithSummary("Get students subscribed to the course");

        _ = cources.MapPost("/{id:guid}/students", async Task<Results<Created, ProblemHttpResult>>
            (Guid id, [FromBody] SubscribeToCourseRequest request, IMediator mediator, CancellationToken cancellationToken) =>
            {
                var command = new SubscribeStudentToCourse(id, request.StudentId);
                var res = await mediator.ExecuteAsync<SubscribeStudentToCourse, StudentCourseSubscriptionState>(command, cancellationToken)
                            .ConfigureAwait(false);

                if (res.IsSuccess)
                {
                    return Created();
                }

                return Problem(res.Error);
            })
            .WithName("SubscribeStudent")
            .WithSummary("Subscribe a student to the course");

        var students = edu.MapGroup("students").WithTags("Edu - Students");

        _ = students.MapGet("/", async (IMediator mediator, CancellationToken cancellationToken) =>
            {
                var res = await mediator.QueryAsync<GetActiveStudents, ActiveStudents>(new GetActiveStudents(), cancellationToken)
                            .ConfigureAwait(false);

                return Ok(res ?? new ActiveStudents { Students = [] });
            })
            .WithName("GetStudents")
            .WithSummary("Get students");

        _ = students.MapPost("/", async Task<Results<CreatedAtRoute<Student>, ProblemHttpResult>>
            ([FromBody] RegisterStudentRequest request, IMediator mediator, CancellationToken cancellationToken) =>
            {
                var id = Guid.NewGuid();
                var name = request.Name;
                var res = await mediator.ExecuteAsync<RegisterStudent, StudentState>(new RegisterStudent(id, name), cancellationToken)
                            .ConfigureAwait(false);

                if (res.IsSuccess)
                {
                    return CreatedAtRoute(new Student(id, name), "GetStudent", new { id });
                }

                return Problem(res.Error);
            })
            .WithName("RegisterStudent")
            .WithSummary("Register a student");

        _ = students.MapGet("/{id:guid}", async Task<Results<Ok<Student>, NotFound>>
            (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
            {
                var res = await mediator.QueryAsync<GetStudent, StudentState>(new GetStudent(id), cancellationToken)
                            .ConfigureAwait(false);

                if (res is not null)
                {
                    return Ok(new Student(res.Id, res.Name));
                }

                return NotFound();
            })
            .WithName("GetStudent")
            .WithSummary("Get a student by ID");
    }

    static ProblemHttpResult Problem(DomainRuleError err) =>
        TypedResults.Problem(
            type: $"urn:edu:error:{err.Code.ToLowerInvariant()}",
            detail: err.Message,
            title: "Business rule violation",
            statusCode: StatusCodes.Status422UnprocessableEntity);

#pragma warning disable CA1515 // Consider making public types internal

    /// <summary>
    /// Request payload for creating a new course.
    /// </summary>
    /// <param name="Name">The name of the course.</param>
    /// <example>
    /// {
    ///   "name": "Microservices Architecture"
    /// }
    /// </example>
    public sealed record CreateCourseRequest([Required] string Name);

    /// <summary>
    /// Request payload for registering a new student.
    /// </summary>
    /// <param name="Name">The full name of the student.</param>
    /// <example>
    /// {
    ///   "name": "Roy A. Wilson"
    /// }
    /// </example>
    public sealed record RegisterStudentRequest([Required] string Name);

    /// <summary>
    /// Request payload for subscribe a student to a specific course.
    /// </summary>
    /// <param name="StudentId">The unique identifier of the student.</param>
    /// <example>
    /// {
    ///   "student_id": "94874fba-2c93-46e7-80fb-01a480cc77bb",
    /// }
    /// </example>
    public sealed record SubscribeToCourseRequest(Guid StudentId);

    /// <summary>
    /// Represents the domain read-state containing course name.
    /// </summary>
    /// <example>
    /// {
    ///   "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    ///   "name": "Microservices Architecture"
    /// }
    /// </example>
    public sealed record Course([Required] Guid Id, [Required] string Name);

    /// <summary>
    /// Represents the domain read-state containing student name.
    /// </summary>
    /// <param name="Id">The unique identifier of the student.</param>
    /// <param name="Name">Student name.</param>
    /// <example>
    /// {
    ///   "id": "94874fba-2c93-46e7-80fb-01a480cc77bb",
    ///   "name": "Roy A. Wilson"
    /// }
    /// </example>
    public sealed record Student([Required] Guid Id, [Required] string Name);

#pragma warning restore CA1515 // Consider making public types internal
}
