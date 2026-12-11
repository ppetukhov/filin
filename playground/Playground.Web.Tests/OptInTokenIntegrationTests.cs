using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

using OptInToken.ReadModels;

using Playground.Web.Tests;

using ValueObjects;

namespace OptInToken.Tests;

/// <summary>
/// Integration tests for the Opt-In Token REST API endpoints.
/// Verifies double opt-in registration initiation, OTP verification, single-use guarantees, expiration limits, and queries.
/// </summary>
[Trait("Category", "Integration")]
public sealed class OptInTokenIntegrationTests(DockerComposeFixture factory) : IClassFixture<DockerComposeFixture>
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

    /// <summary>
    /// Verifies that initiating a sign-up with explicit OTP returns HTTP 201 CreatedAtRoute and persists the pending opt-in view.
    /// </summary>
    [Fact]
    public async Task InitiateSignUp_ShouldReturn201Created_WhenValidRequest()
    {
        // Arrange
        var email = new EmailAddress($"user-{Guid.NewGuid():N}@example.com");
        var otp = new Otp("123456");
        var request = new InitiateSignUpRequest(email, "Alice Smith", otp, 30);

        // Act
        var response = await _client.PostAsJsonAsync("/opt-in-token/sign-ups", request, JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);

        var payload = await response.Content.ReadFromJsonAsync<InitiateSignUpResponse>(JsonOptions, cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(payload);
        Assert.Equal(email, payload.EmailAddress);
        Assert.Equal(otp, payload.Otp);
        Assert.Equal("Alice Smith", payload.Name);
        Assert.NotNull(payload.ExpiresAt);

        // Verify GET endpoint returns pending status
        var getResponse = await _client.GetAsync(new Uri($"/opt-in-token/sign-ups/{email.Value}/{otp.Value}", UriKind.Relative), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var view = await getResponse.Content.ReadFromJsonAsync<OptInView>(JsonOptions, cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(view);
        Assert.Equal(email, view.EmailAddress);
        Assert.Equal(otp, view.Otp);
        Assert.Equal("Alice Smith", view.Name);
        Assert.False(view.IsConfirmed);
    }

    /// <summary>
    /// Verifies that when an OTP code is omitted, the system automatically generates a cryptographically secure OTP code.
    /// </summary>
    [Fact]
    public async Task InitiateSignUp_ShouldGenerateOtp_WhenOtpIsOmitted()
    {
        // Arrange
        var email = new EmailAddress($"auto-otp-{Guid.NewGuid():N}@example.com");
        var request = new InitiateSignUpRequest(email, "Bob Jones", null, 60);

        // Act
        var response = await _client.PostAsJsonAsync("/opt-in-token/sign-ups", request, JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<InitiateSignUpResponse>(JsonOptions, cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(payload);
        Assert.Equal(email, payload.EmailAddress);
        Assert.False(string.IsNullOrWhiteSpace(payload.Otp.Value));
        Assert.Equal(6, payload.Otp.Value.Length);
    }

    /// <summary>
    /// Verifies that initiating a duplicate sign-up request for an active, non-expired OTP returns HTTP 422 Unprocessable Entity.
    /// </summary>
    [Fact]
    public async Task InitiateSignUp_ShouldReturn422UnprocessableEntity_WhenAlreadyPending()
    {
        // Arrange
        var email = new EmailAddress($"dup-{Guid.NewGuid():N}@example.com");
        var otp = new Otp("888888");
        var request = new InitiateSignUpRequest(email, "Charlie Brown", otp, 60);

        // First initiation
        var firstResponse = await _client.PostAsJsonAsync("/opt-in-token/sign-ups", request, JsonOptions, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);

        // Act - Attempt duplicate initiation
        var secondResponse = await _client.PostAsJsonAsync("/opt-in-token/sign-ups", request, JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.UnprocessableEntity, secondResponse.StatusCode);

        var problem = await secondResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal("urn:opt-in-token:error:sign_up_already_pending", problem.GetProperty("type").GetString());
    }

    /// <summary>
    /// Verifies that confirming a sign-up with a valid OTP code returns HTTP 200 OK and updates the registration status to confirmed.
    /// </summary>
    [Fact]
    public async Task ConfirmSignUp_ShouldReturn200Ok_WhenValidOtpProvided()
    {
        // Arrange
        var email = new EmailAddress($"confirm-{Guid.NewGuid():N}@example.com");
        var otp = new Otp("654321");
        var initRequest = new InitiateSignUpRequest(email, "Diana Prince", otp, 60);

        var initResponse = await _client.PostAsJsonAsync("/opt-in-token/sign-ups", initRequest, JsonOptions, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, initResponse.StatusCode);

        var confirmRequest = new ConfirmSignUpRequest(email, otp);

        // Act
        var confirmResponse = await _client.PostAsJsonAsync("/opt-in-token/sign-ups/confirm", confirmRequest, JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, confirmResponse.StatusCode);

        var payload = await confirmResponse.Content.ReadFromJsonAsync<ConfirmSignUpResponse>(JsonOptions, cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(payload);
        Assert.Equal(email, payload.EmailAddress);
        Assert.Equal(otp, payload.Otp);
        Assert.True(payload.IsConfirmed);

        // Verify GET endpoint reflects confirmed status
        var getResponse = await _client.GetAsync(new Uri($"/opt-in-token/sign-ups/{email.Value}/{otp.Value}", UriKind.Relative), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var view = await getResponse.Content.ReadFromJsonAsync<OptInView>(JsonOptions, cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(view);
        Assert.True(view.IsConfirmed);
        Assert.NotNull(view.ConfirmedAt);
    }

    /// <summary>
    /// Verifies that confirming a non-existing email or OTP combination returns HTTP 422 Unprocessable Entity.
    /// </summary>
    [Fact]
    public async Task ConfirmSignUp_ShouldReturn422UnprocessableEntity_WhenOtpNotFound()
    {
        // Arrange
        var email = new EmailAddress($"unknown-{Guid.NewGuid():N}@example.com");
        var otp = new Otp("000000");
        var request = new ConfirmSignUpRequest(email, otp);

        // Act
        var response = await _client.PostAsJsonAsync("/opt-in-token/sign-ups/confirm", request, JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal("urn:opt-in-token:error:opt_in_not_found", problem.GetProperty("type").GetString());
    }

    /// <summary>
    /// Verifies that attempting to confirm an already used OTP code returns HTTP 422 Unprocessable Entity.
    /// </summary>
    [Fact]
    public async Task ConfirmSignUp_ShouldReturn422UnprocessableEntity_WhenOtpAlreadyUsed()
    {
        // Arrange
        var email = new EmailAddress($"reuse-{Guid.NewGuid():N}@example.com");
        var otp = new Otp("777777");
        var initRequest = new InitiateSignUpRequest(email, "Edward Nygma", otp, 60);

        await _client.PostAsJsonAsync("/opt-in-token/sign-ups", initRequest, JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        var confirmRequest = new ConfirmSignUpRequest(email, otp);

        // First confirmation succeeds
        var firstConfirm = await _client.PostAsJsonAsync("/opt-in-token/sign-ups/confirm", confirmRequest, JsonOptions, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, firstConfirm.StatusCode);

        // Act - Second confirmation attempt
        var secondConfirm = await _client.PostAsJsonAsync("/opt-in-token/sign-ups/confirm", confirmRequest, JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.UnprocessableEntity, secondConfirm.StatusCode);

        var problem = await secondConfirm.Content.ReadFromJsonAsync<JsonElement>(JsonOptions, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal("urn:opt-in-token:error:otp_already_used", problem.GetProperty("type").GetString());
    }

    /// <summary>
    /// Verifies that querying a non-existent opt-in registration returns HTTP 404 Not Found.
    /// </summary>
    [Fact]
    public async Task GetOptInByEmailAndOtp_ShouldReturn404NotFound_WhenOptInDoesNotExist()
    {
        // Act
        var response = await _client.GetAsync(new Uri($"/opt-in-token/sign-ups/nonexistent-{Guid.NewGuid():N}@example.com/999999", UriKind.Relative), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    /// <summary>
    /// Verifies that querying all opt-in registrations returns HTTP 200 OK with a non-null collection view.
    /// </summary>
    [Fact]
    public async Task GetAllOptIns_ShouldReturn200Ok_WithListOfOptIns()
    {
        // Arrange
        var email = new EmailAddress($"list-{Guid.NewGuid():N}@example.com");
        var otp = new Otp("112233");
        var initRequest = new InitiateSignUpRequest(email, "Fiona Gallagher", otp, 60);

        await _client.PostAsJsonAsync("/opt-in-token/sign-ups", initRequest, JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        // Act
        var response = await _client.GetAsync(new Uri("/opt-in-token/sign-ups", UriKind.Relative), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var view = await response.Content.ReadFromJsonAsync<OptInsView>(JsonOptions, cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(view);
        Assert.Contains(view.OptIns, item => item.EmailAddress == email && item.Otp == otp);
    }
}
