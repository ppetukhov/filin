using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

using Playground.Web.Tests;

using UniqueUsername.ReadModels;

using ValueObjects;

namespace UniqueUsername.Tests;

/// <summary>
/// Integration tests for the Unique Username REST API endpoints.
/// Verifies username-based account identity, registration, username changes, account closure, and retention rules.
/// </summary>
[Trait("Category", "Integration")]
public sealed class UniqueUsernameIntegrationTests(DockerComposeFixture factory)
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
    /// Verifies that registering a new account returns HTTP 201 Created with a Location header and that the account is queryable by username and in the account list.
    /// </summary>
    [Fact]
    public async Task RegisterAccount_ShouldReturn201CreatedAndBeQueryable_WhenUsernameIsNew()
    {
        // Arrange
        var username = CreateUsername("register");
        var request = new RegisterAccountRequest(username);

        // Act
        var response = await _client.PostAsJsonAsync("/unique-username/accounts", request, JsonOptions, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.Contains($"/unique-username/accounts/{username.Value}", response.Headers.Location.ToString(), StringComparison.Ordinal);

        var view = await GetAccountAsync(username);
        Assert.Equal(username, view.Username);
        Assert.True(view.IsActive);
        Assert.Null(view.ClosedAt);

        var listResponse = await _client.GetAsync(new Uri("/unique-username/accounts", UriKind.Relative), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);

        var accountsView = await listResponse.Content.ReadFromJsonAsync<AccountsView>(JsonOptions, TestContext.Current.CancellationToken);
        Assert.NotNull(accountsView);
        Assert.Contains(accountsView.Accounts, account => account.Username == username && account.IsActive && account.ClosedAt is null);
    }

    /// <summary>
    /// Verifies that registering a duplicate username returns HTTP 422 Unprocessable Entity with a username_taken problem type.
    /// </summary>
    [Fact]
    public async Task RegisterAccount_ShouldReturn422UnprocessableEntity_WhenUsernameAlreadyTaken()
    {
        // Arrange
        var username = CreateUsername("duplicate");
        await RegisterAccountOrThrowAsync(username);

        // Act
        var response = await RegisterAccountAsync(username);

        // Assert
        await AssertProblemAsync(response, "urn:unique-username:error:username_taken");
    }

    /// <summary>
    /// Verifies that changing a username returns HTTP 204 No Content, activates the new username, and marks the old username as inactive with a closure timestamp.
    /// </summary>
    [Fact]
    public async Task ChangeUsername_ShouldReleaseOldUsernameAndClaimNewUsername()
    {
        // Arrange
        var currentUsername = CreateUsername("change-current");
        var newUsername = CreateUsername("change-new");
        await RegisterAccountOrThrowAsync(currentUsername);

        // Act
        var response = await ChangeUsernameAsync(currentUsername, newUsername);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var newUsernameView = await GetAccountAsync(newUsername);
        Assert.Equal(newUsername, newUsernameView.Username);
        Assert.True(newUsernameView.IsActive);
        Assert.Null(newUsernameView.ClosedAt);

        var oldUsernameView = await GetAccountAsync(currentUsername);
        Assert.Equal(currentUsername, oldUsernameView.Username);
        Assert.False(oldUsernameView.IsActive);
        Assert.NotNull(oldUsernameView.ClosedAt);
    }

    /// <summary>
    /// Verifies that changing to an already taken username returns HTTP 422 Unprocessable Entity while leaving both accounts unchanged.
    /// </summary>
    [Fact]
    public async Task ChangeUsername_ShouldReturn422UnprocessableEntity_WhenNewUsernameAlreadyTaken()
    {
        // Arrange
        var currentUsername = CreateUsername("taken-current");
        var takenUsername = CreateUsername("taken-target");
        await RegisterAccountOrThrowAsync(currentUsername);
        await RegisterAccountOrThrowAsync(takenUsername);

        // Act
        var response = await ChangeUsernameAsync(currentUsername, takenUsername);

        // Assert
        await AssertProblemAsync(response, "urn:unique-username:error:username_taken");

        var takenUsernameView = await GetAccountAsync(takenUsername);
        Assert.Equal(takenUsername, takenUsernameView.Username);
        Assert.True(takenUsernameView.IsActive);

        var currentUsernameView = await GetAccountAsync(currentUsername);
        Assert.Equal(currentUsername, currentUsernameView.Username);
        Assert.True(currentUsernameView.IsActive);
        Assert.Null(currentUsernameView.ClosedAt);
    }

    /// <summary>
    /// Verifies that changing the username of a nonexistent account returns HTTP 422 Unprocessable Entity with an account_not_found problem type.
    /// </summary>
    [Fact]
    public async Task ChangeUsername_ShouldReturn422UnprocessableEntity_WhenAccountDoesNotExist()
    {
        // Arrange
        var currentUsername = CreateUsername("missing-current");
        var newUsername = CreateUsername("missing-new");

        // Act
        var response = await ChangeUsernameAsync(currentUsername, newUsername);

        // Assert
        await AssertProblemAsync(response, "urn:unique-username:error:account_not_found");
    }

    /// <summary>
    /// Verifies that closing an account returns HTTP 204 No Content and marks the account as inactive with a closure timestamp.
    /// </summary>
    [Fact]
    public async Task CloseAccount_ShouldReturn204NoContentAndMarkAccountClosed()
    {
        // Arrange
        var username = CreateUsername("close");
        await RegisterAccountOrThrowAsync(username);

        // Act
        var response = await CloseAccountAsync(username);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var view = await GetAccountAsync(username);
        Assert.Equal(username, view.Username);
        Assert.False(view.IsActive);
        Assert.NotNull(view.ClosedAt);
    }

    /// <summary>
    /// Verifies that closing an already closed account returns HTTP 422 Unprocessable Entity with an account_closed problem type.
    /// </summary>
    [Fact]
    public async Task CloseAccount_ShouldReturn422UnprocessableEntity_WhenAccountAlreadyClosed()
    {
        // Arrange
        var username = CreateUsername("close-twice");
        await RegisterAccountOrThrowAsync(username);
        var firstClose = await CloseAccountAsync(username);
        Assert.Equal(HttpStatusCode.NoContent, firstClose.StatusCode);

        // Act
        var secondClose = await CloseAccountAsync(username);

        // Assert
        await AssertProblemAsync(secondClose, "urn:unique-username:error:account_closed");
    }

    /// <summary>
    /// Verifies that closing a nonexistent account returns HTTP 422 Unprocessable Entity with an account_not_found problem type.
    /// </summary>
    [Fact]
    public async Task CloseAccount_ShouldReturn422UnprocessableEntity_WhenAccountDoesNotExist()
    {
        // Arrange
        var username = CreateUsername("close-missing");

        // Act
        var response = await CloseAccountAsync(username);

        // Assert
        await AssertProblemAsync(response, "urn:unique-username:error:account_not_found");
    }

    /// <summary>
    /// Verifies that a username released by closing an account cannot be re-registered during its retention period.
    /// </summary>
    [Fact]
    public async Task RegisterAccount_ShouldReturn422UnprocessableEntity_WhenUsernameReleasedByCloseIsRetained()
    {
        // Arrange
        var username = CreateUsername("retain-close");
        await RegisterAccountOrThrowAsync(username);
        var closeResponse = await CloseAccountAsync(username);
        Assert.Equal(HttpStatusCode.NoContent, closeResponse.StatusCode);

        // Act
        var response = await RegisterAccountAsync(username);

        // Assert
        await AssertProblemAsync(response, "urn:unique-username:error:username_taken");
    }

    /// <summary>
    /// Verifies that a username released by changing usernames cannot be re-registered during its retention period.
    /// </summary>
    [Fact]
    public async Task RegisterAccount_ShouldReturn422UnprocessableEntity_WhenUsernameReleasedByChangeIsRetained()
    {
        // Arrange
        var oldUsername = CreateUsername("retain-change-old");
        var newUsername = CreateUsername("retain-change-new");
        await RegisterAccountOrThrowAsync(oldUsername);
        var changeResponse = await ChangeUsernameAsync(oldUsername, newUsername);
        Assert.Equal(HttpStatusCode.NoContent, changeResponse.StatusCode);

        // Act
        var response = await RegisterAccountAsync(oldUsername);

        // Assert
        await AssertProblemAsync(response, "urn:unique-username:error:username_taken");
    }

    /// <summary>
    /// Verifies that changing to the same current username returns HTTP 422 Unprocessable Entity with a username_taken problem type.
    /// </summary>
    [Fact]
    public async Task ChangeUsername_ShouldReturn422UnprocessableEntity_WhenNewUsernameEqualsCurrentUsername()
    {
        // Arrange
        var username = CreateUsername("same");
        await RegisterAccountOrThrowAsync(username);

        // Act
        var response = await ChangeUsernameAsync(username, username);

        // Assert
        await AssertProblemAsync(response, "urn:unique-username:error:username_taken");
    }

    #region Helpers

    static Username CreateUsername(string prefix) => new($"{prefix}-{Guid.NewGuid():N}");

    Task<HttpResponseMessage> RegisterAccountAsync(Username username) =>
        _client.PostAsJsonAsync("/unique-username/accounts", new RegisterAccountRequest(username), JsonOptions, TestContext.Current.CancellationToken);

    async Task RegisterAccountOrThrowAsync(Username username)
    {
        var response = await RegisterAccountAsync(username);
        response.EnsureSuccessStatusCode();
    }

    Task<HttpResponseMessage> ChangeUsernameAsync(Username currentUsername, Username newUsername) =>
        _client.PatchAsJsonAsync(
            $"/unique-username/accounts/{currentUsername.Value}",
            new ChangeUsernameRequest(newUsername),
            JsonOptions,
            TestContext.Current.CancellationToken);

    Task<HttpResponseMessage> CloseAccountAsync(Username username) =>
        _client.DeleteAsync(new Uri($"/unique-username/accounts/{username.Value}", UriKind.Relative), TestContext.Current.CancellationToken);

    async Task<AccountView> GetAccountAsync(Username username)
    {
        var response = await _client.GetAsync(new Uri($"/unique-username/accounts/{username.Value}", UriKind.Relative), TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();

        var view = await response.Content.ReadFromJsonAsync<AccountView>(JsonOptions, TestContext.Current.CancellationToken);
        return view!;
    }

    static async Task AssertProblemAsync(HttpResponseMessage response, string expectedType)
    {
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions, TestContext.Current.CancellationToken);
        Assert.Equal(expectedType, problem.GetProperty("type").GetString());
    }

    #endregion
}
