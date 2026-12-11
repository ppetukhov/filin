using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

using Playground.Web.Tests;

using PreventRecordDuplication.ReadModels;

using ValueObjects;

namespace PreventRecordDuplication.Tests;

/// <summary>
/// Integration tests for the Prevent Record Duplication REST API endpoints.
/// Verifies order placement with idempotency token header/body resolution, duplicate request rejection, and queries.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="PreventRecordDuplicationIntegrationTests"/> class with the web application factory.
/// </remarks>
/// <param name="factory">The web application factory instance.</param>
[Trait("Category", "Integration")]
public sealed class PreventRecordDuplicationIntegrationTests(DockerComposeFixture factory) : IClassFixture<DockerComposeFixture>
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
    /// Verifies that placing an order with a client-supplied HTTP header idempotency token returns HTTP 201 CreatedAtRoute and persists the order view.
    /// </summary>
    [Fact]
    public async Task PlaceOrder_ShouldReturn201Created_WhenValidRequestWithHeaderToken()
    {
        // Arrange
        var headerToken = $"hdr-{Guid.NewGuid():N}";
        var request = new PlaceOrderRequest(null, null, "Alice Smith");

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "/prevent-record-duplication/orders")
        {
            Content = JsonContent.Create(request, options: JsonOptions)
        };
        httpRequest.Headers.Add("X-Idempotency-Token", headerToken);

        // Act
        var response = await _client.SendAsync(httpRequest, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);

        var payload = await response.Content.ReadFromJsonAsync<PlaceOrderResponse>(JsonOptions, cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(payload);
        Assert.Equal(headerToken, payload.IdempotencyToken.Value);
        Assert.Equal("Alice Smith", payload.CustomerName);
        Assert.False(string.IsNullOrWhiteSpace(payload.OrderId.Value));

        // Verify GET endpoint returns the placed order
        var getResponse = await _client.GetAsync(new Uri($"/prevent-record-duplication/orders/{payload.OrderId}", UriKind.Relative), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var view = await getResponse.Content.ReadFromJsonAsync<OrderView>(JsonOptions, cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(view);
        Assert.Equal(payload.OrderId, view.OrderId);
        Assert.Equal(payload.IdempotencyToken, view.IdempotencyToken);
        Assert.Equal("Alice Smith", view.CustomerName);
    }

    /// <summary>
    /// Verifies that when the HTTP header is absent, the system falls back to the idempotency token provided in the JSON body.
    /// </summary>
    [Fact]
    public async Task PlaceOrder_ShouldUseBodyToken_WhenHeaderIsOmitted()
    {
        // Arrange
        var bodyToken = new IdempotencyToken($"body-{Guid.NewGuid():N}");
        var request = new PlaceOrderRequest(null, bodyToken, "Bob Jones");

        // Act
        var response = await _client.PostAsJsonAsync("/prevent-record-duplication/orders", request, JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<PlaceOrderResponse>(JsonOptions, cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(payload);
        Assert.Equal(bodyToken, payload.IdempotencyToken);
        Assert.Equal("Bob Jones", payload.CustomerName);
    }

    /// <summary>
    /// Verifies that when both header and body tokens are omitted, the system auto-generates an idempotency token.
    /// </summary>
    [Fact]
    public async Task PlaceOrder_ShouldAutoGenerateToken_WhenHeaderAndBodyTokensAreOmitted()
    {
        // Arrange
        var request = new PlaceOrderRequest(null, null, "Charlie Brown");

        // Act
        var response = await _client.PostAsJsonAsync("/prevent-record-duplication/orders", request, JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<PlaceOrderResponse>(JsonOptions, cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(payload);
        Assert.False(string.IsNullOrWhiteSpace(payload.IdempotencyToken.Value));
        Assert.StartsWith("tok-", payload.IdempotencyToken.Value, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies that the HTTP header 'X-Idempotency-Token' takes priority over the body token property if both are provided.
    /// </summary>
    [Fact]
    public async Task PlaceOrder_ShouldPrioritizeHeaderTokenOverBodyToken()
    {
        // Arrange
        var headerToken = $"hdr-pri-{Guid.NewGuid():N}";
        var bodyToken = new IdempotencyToken($"body-sec-{Guid.NewGuid():N}");
        var request = new PlaceOrderRequest(null, bodyToken, "Diana Prince");

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "/prevent-record-duplication/orders")
        {
            Content = JsonContent.Create(request, options: JsonOptions)
        };
        httpRequest.Headers.Add("X-Idempotency-Token", headerToken);

        // Act
        var response = await _client.SendAsync(httpRequest, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<PlaceOrderResponse>(JsonOptions, cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(payload);
        Assert.Equal(headerToken, payload.IdempotencyToken.Value);
    }

    /// <summary>
    /// Verifies that submitting a duplicate request with an already used idempotency token returns HTTP 422 Unprocessable Entity.
    /// </summary>
    [Fact]
    public async Task PlaceOrder_ShouldReturn422UnprocessableEntity_WhenIdempotencyTokenIsReused()
    {
        // Arrange
        var token = new IdempotencyToken($"reuse-{Guid.NewGuid():N}");
        var request = new PlaceOrderRequest(null, token, "Edward Nygma");

        // First placement succeeds
        var firstResponse = await _client.PostAsJsonAsync("/prevent-record-duplication/orders", request, JsonOptions, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);

        // Act - Second submission attempt with the same token
        var secondRequest = new PlaceOrderRequest(null, token, "Edward Nygma Duplicate");
        var secondResponse = await _client.PostAsJsonAsync("/prevent-record-duplication/orders", secondRequest, JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.UnprocessableEntity, secondResponse.StatusCode);

        var problem = await secondResponse.Content.ReadFromJsonAsync<JsonElement>(JsonOptions, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal("urn:prevent-record-duplication:error:idempotency_token_already_used", problem.GetProperty("type").GetString());
    }

    /// <summary>
    /// Verifies that querying a non-existent order identifier returns HTTP 404 Not Found.
    /// </summary>
    [Fact]
    public async Task GetOrderById_ShouldReturn404NotFound_WhenOrderDoesNotExist()
    {
        // Act
        var response = await _client.GetAsync(new Uri($"/prevent-record-duplication/orders/ord-nonexistent-{Guid.NewGuid():N}", UriKind.Relative), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    /// <summary>
    /// Verifies that querying all placed orders returns HTTP 200 OK with a non-null collection view.
    /// </summary>
    [Fact]
    public async Task GetAllOrders_ShouldReturn200Ok_WithListOfOrders()
    {
        // Arrange
        var orderId = new OrderId($"ord-list-{Guid.NewGuid():N}");
        var request = new PlaceOrderRequest(orderId, null, "Fiona Gallagher");

        await _client.PostAsJsonAsync("/prevent-record-duplication/orders", request, JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        // Act
        var response = await _client.GetAsync(new Uri("/prevent-record-duplication/orders", UriKind.Relative), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var view = await response.Content.ReadFromJsonAsync<OrdersView>(JsonOptions, cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(view);
        Assert.Contains(view.Orders, item => item.OrderId == orderId && item.CustomerName == "Fiona Gallagher");
    }
}
