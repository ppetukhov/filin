using Filin;
using Filin.DependencyInjection;

using QuickStart;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddProblemDetails()
    .AddFilin()
    .AddEventStorePostgres()
    .AddProjectionStoreAdoNet()
    .AddTypeManifestAssembly(typeof(DomainEvents.V1.CourseCreated).Assembly);

var app = builder.Build();

// <snippet:subscribe-endpoint>
app.MapPost("/api/courses/{courseId:guid}/subscriptions", async (
    Guid courseId,
    SubscribeRequest request,
    IMediator mediator,
    CancellationToken cancellationToken) =>
{
    var command = new SubscribeStudentToCourse(courseId, request.StudentId);

    var result = await mediator.ExecuteAsync<SubscribeStudentToCourse, StudentCourseSubscriptionState>(
        command,
        cancellationToken);

    if (result.IsSuccess)
    {
        return Results.Ok(result.State);
    }

    return Results.Problem(
        detail: result.Error.Message,
        statusCode: StatusCodes.Status422UnprocessableEntity,
        title: "Business Rule Violation",
        extensions: new Dictionary<string, object?>
        {
            ["code"] = result.Error.Code
        });
});
// </snippet:subscribe-endpoint>

app.MapPost("/api/courses", async (
    CreateCourseRequest request,
    IMediator mediator,
    CancellationToken cancellationToken) =>
{
    var command = new CreateCourse(request.CourseId, request.Name);
    var result = await mediator.ExecuteAsync<CreateCourse, CourseNameState>(command, cancellationToken);

    return result.IsSuccess
        ? Results.Created($"/api/courses/{request.CourseId}", result.State)
        : Results.Problem(
            detail: result.Error.Message,
            statusCode: StatusCodes.Status422UnprocessableEntity,
            title: "Business Rule Violation",
            extensions: new Dictionary<string, object?> { ["code"] = result.Error.Code });
});

app.MapPost("/api/students", async (
    RegisterStudentRequest request,
    IMediator mediator,
    CancellationToken cancellationToken) =>
{
    var command = new RegisterStudent(request.StudentId, request.Name);
    var result = await mediator.ExecuteAsync<RegisterStudent, StudentRegistrationState>(
        command,
        cancellationToken);

    return result.IsSuccess
        ? Results.Created($"/api/students/{request.StudentId}", result.State)
        : Results.Problem(
            detail: result.Error.Message,
            statusCode: StatusCodes.Status422UnprocessableEntity,
            title: "Business Rule Violation",
            extensions: new Dictionary<string, object?> { ["code"] = result.Error.Code });
});

app.MapGet("/api/courses", async (IMediator mediator, CancellationToken cancellationToken) =>
{
    var result = await mediator.QueryAsync<GetActiveCourses, ActiveCourses>(
        new GetActiveCourses(),
        cancellationToken);

    return Results.Ok(result ?? new ActiveCourses
    {
        Courses = System.Collections.Immutable.ImmutableDictionary<Guid, string>.Empty
    });
});

app.Run();
