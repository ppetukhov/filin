using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

using Edu.ReadModels;

using Playground.Web.Tests;

using ValueObjects;

namespace Edu.Tests;

/// <summary>
/// Integration tests verifying end-to-end API workflows and business rule invariants for the Edu (Course Subscriptions) domain.
/// </summary>
/// <param name="factory">The DockerComposeFixture for the test web server environment.</param>
[Trait("Category", "Integration")]
public sealed class EduIntegrationTests(DockerComposeFixture factory)
{
    readonly HttpClient _client = factory.Client;

    static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        Converters =
        {
            new JsonStringEnumConverter(),
            new ValueObjectJsonConverter()
        }
    };

    #region Feature 1: Course Lifecycle & Name Uniqueness

    [Fact]
    public async Task CreateCourse_ShouldReturn201Created_WhenCourseIsNew()
    {
        // Arrange
        var courseName = $"C# & Event Sourcing-{Guid.NewGuid():N}";
        var request = new CreateCourseRequest(courseName);

        // Act
        var response = await _client.PostAsJsonAsync("/edu/courses", request, JsonOptions, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.Contains($"/edu/courses/", response.Headers.Location.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task CreateCourse_ShouldReturn422UnprocessableEntity_WhenCourseNameAlreadyExists()
    {
        // Arrange
        var existingCourseName = $"Unique-Name-{Guid.NewGuid():N}";
        await _client.PostAsJsonAsync("/edu/courses", new CreateCourseRequest(existingCourseName), JsonOptions, TestContext.Current.CancellationToken);

        // Act: Attempt to create another course with the exact same name
        var duplicateNameRequest = new CreateCourseRequest(existingCourseName);
        var response = await _client.PostAsJsonAsync("/edu/courses", duplicateNameRequest, JsonOptions, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal("urn:edu:error:duplicate_course_name", problem.GetProperty("type").GetString());
    }

    #endregion

    #region Feature 2: Student Registration

    [Fact]
    public async Task RegisterStudent_ShouldReturn201Created_WhenStudentIsNew()
    {
        // Arrange
        var studentName = "Alice Smith";
        var request = new RegisterStudentRequest(studentName);

        // Act
        var response = await _client.PostAsJsonAsync("/edu/students", request, JsonOptions, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
    }

    #endregion

    #region Feature 3: Subscriptions & DCB Cross-Boundary Constraints

    [Fact]
    public async Task SubscribeStudent_ShouldReturn200OK_WhenValid()
    {
        // Arrange
        var courseId = await CreateCourseAsync("Domain-Driven Design");
        var studentId = await RegisterStudentAsync("Charlie Brown");

        // Act
        var response = await SubscribeStudentAsync(courseId, studentId);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var subscriptions = await GetCourseSubscriptionsAsync(courseId);
        Assert.NotNull(subscriptions);
        Assert.Contains(studentId, subscriptions.Students);
    }

    [Fact]
    public async Task SubscribeStudent_ShouldReturn422UnprocessableEntity_WhenAlreadySubscribed()
    {
        // Arrange
        var courseId = await CreateCourseAsync("Event Sourcing 101");
        var studentId = await RegisterStudentAsync("Diana Prince");

        await SubscribeStudentAsync(courseId, studentId);

        // Act: Attempt to subscribe to the same course twice
        var duplicateSubResponse = await SubscribeStudentAsync(courseId, studentId);

        // Assert
        Assert.Equal(HttpStatusCode.UnprocessableEntity, duplicateSubResponse.StatusCode);

        var problem = await duplicateSubResponse.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal("urn:edu:error:student_already_subscribed", problem.GetProperty("type").GetString());
    }

    [Fact]
    public async Task SubscribeStudent_ShouldReturn422UnprocessableEntity_WhenCourseCapacityIsReached()
    {
        // Arrange: Default course capacity in decider is 25
        var courseId = await CreateCourseAsync("High-Demand Workshop");

        for (var i = 0; i < 25; i++)
        {
            var student = await RegisterStudentAsync($"Student-{i}");
            var subRes = await SubscribeStudentAsync(courseId, student);
            Assert.Equal(HttpStatusCode.Created, subRes.StatusCode);
        }

        // Act: 26th student attempts to subscribe to the full course
        var excessStudent = await RegisterStudentAsync("Excess Student");
        var response = await SubscribeStudentAsync(courseId, excessStudent);

        // Assert
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal("urn:edu:error:course_subscription_limit_reached", problem.GetProperty("type").GetString());
    }

    [Fact]
    public async Task SubscribeStudent_ShouldReturn422UnprocessableEntity_WhenStudentReachesMaxSubscriptions()
    {
        // Arrange: Maximum active subscriptions per student is 10
        var studentId = await RegisterStudentAsync("Eager Learner");

        for (var i = 0; i < 10; i++)
        {
            var course = await CreateCourseAsync($"Course-{i}-{Guid.NewGuid():N}");
            var subRes = await SubscribeStudentAsync(course, studentId);
            Assert.Equal(HttpStatusCode.Created, subRes.StatusCode);
        }

        // Act: Attempting to subscribe to the 11th course
        var _11thCourse = await CreateCourseAsync($"Course-11-{Guid.NewGuid():N}");
        var response = await SubscribeStudentAsync(_11thCourse, studentId);

        // Assert
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal("urn:edu:error:student_subscription_limit_reached", problem.GetProperty("type").GetString());
    }

    #endregion

    #region Helpers

    async Task<CourseId> CreateCourseAsync(string namePrefix)
    {
        var name = $"{namePrefix}-{Guid.NewGuid():N}";
        var request = new CreateCourseRequest(name);

        var response = await _client.PostAsJsonAsync("/edu/courses", request, JsonOptions, TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();

        var id = response.Headers.Location?.Segments[^1];

        return CourseId.TryParse(id, out var courseId)
            ? courseId
            : throw new InvalidOperationException($"Failed to parse CourseId from value '{id}'.");
    }

    async Task<StudentId> RegisterStudentAsync(string name)
    {
        var request = new RegisterStudentRequest(name);

        var response = await _client.PostAsJsonAsync("/edu/students", request, JsonOptions, TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();

        var id = response.Headers.Location?.Segments[^1];

        return StudentId.TryParse(id, out var studentId)
            ? studentId
            : throw new InvalidOperationException($"Failed to parse StudentId from value '{id}'.");
    }

    Task<HttpResponseMessage> SubscribeStudentAsync(CourseId courseId, StudentId studentId)
    {
        var request = new SubscribeToCourseRequest(studentId);
        return _client.PostAsJsonAsync($"/edu/courses/{courseId}/students", request, JsonOptions, TestContext.Current.CancellationToken);
    }

    async Task<CourseSubscriptions> GetCourseSubscriptionsAsync(CourseId courseId)
    {
        var response = await _client.GetAsync(new Uri($"/edu/courses/{courseId}/students", UriKind.Relative), TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();

        var view = await response.Content.ReadFromJsonAsync<CourseSubscriptions>(JsonOptions, TestContext.Current.CancellationToken);
        return view!;
    }

    #endregion
}
