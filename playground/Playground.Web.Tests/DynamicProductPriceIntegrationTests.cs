using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

using DynamicProductPrice.ReadModels;

using Playground.Web.Tests;

using ValueObjects;

namespace DynamicProductPrice.Tests;

[Trait("Category", "Integration")]
public sealed class DynamicProductPriceIntegrationTests(DockerComposeFixture factory) : IClassFixture<DockerComposeFixture>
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

    #region Feature 1: Product Management & Catalog Queries

    /// <summary>
    /// Verifies that defining a new product returns HTTP 201 Created and registers the product in the catalog.
    /// </summary>
    [Fact]
    public async Task DefineProduct_ShouldReturn201Created_WithInitialPrice()
    {
        // Arrange
        var productId = new ProductId($"prod-{Guid.NewGuid():N}");
        var request = new DefineProductRequest(productId, "4K Gaming Monitor", new(499.99m));

        // Act
        var response = await _client.PostAsJsonAsync("/dynamic-product-price/products", request, JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var product = await response.Content.ReadFromJsonAsync<ProductResponse>(JsonOptions, cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(product);
        Assert.Equal(productId, product.ProductId);
        Assert.Equal("4K Gaming Monitor", product.Name);
        Assert.Equal(new(499.99m), product.Price);
    }

    /// <summary>
    /// Verifies updating a product price and retrieving its full price history via GET /dynamic-product-price/products/{productId}.
    /// </summary>
    [Fact]
    public async Task ChangeProductPrice_ShouldReturn204NoContent_AndUpdatePriceHistory()
    {
        // Arrange
        var productId = new ProductId($"prod-{Guid.NewGuid():N}");
        await _client.PostAsJsonAsync("/dynamic-product-price/products", new DefineProductRequest(productId, "Wireless Mouse", new(29.99m)), JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        // Act: Update price to 34.99
        var changePriceReq = new ChangePriceRequest(new(34.99m));
        var changeResponse = await _client.PutAsJsonAsync($"/dynamic-product-price/products/{productId}/price", changePriceReq, JsonOptions, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NoContent, changeResponse.StatusCode);

        // Assert: Query product view
        var getResponse = await _client.GetAsync(new Uri($"/dynamic-product-price/products/{productId}", UriKind.Relative), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var productView = await getResponse.Content.ReadFromJsonAsync<ProductView>(JsonOptions, cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(productView);
        Assert.Equal(new(34.99m), productView.CurrentPrice);
        Assert.Equal(2, productView.PriceHistory.Count);
        Assert.Equal(new(34.99m), productView.PriceHistory[0].Price);
        Assert.Equal(new(29.99m), productView.PriceHistory[1].Price);
    }

    /// <summary>
    /// Verifies retrieving all products in the catalog via GET /dynamic-product-price/products.
    /// </summary>
    [Fact]
    public async Task GetAllProducts_ShouldReturn200OK_WithCatalogList()
    {
        // Arrange
        var productId = new ProductId($"prod-{Guid.NewGuid():N}");
        await _client.PostAsJsonAsync("/dynamic-product-price/products", new DefineProductRequest(productId, "Mechanical Keyboard", new(89.99m)), JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        // Act
        var response = await _client.GetAsync(new Uri("/dynamic-product-price/products", UriKind.Relative), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var catalog = await response.Content.ReadFromJsonAsync<ProductsView>(JsonOptions, cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(catalog);
        Assert.NotEmpty(catalog.Products);
    }

    #endregion

    #region Feature 2: Dynamic Price & Grace Period Order Placement

    /// <summary>
    /// Verifies placing an order using the current product price succeeds with HTTP 201 Created and server-generated OrderId.
    /// </summary>
    [Fact]
    public async Task PlaceOrder_ShouldReturn201Created_WhenUsingCurrentPrice()
    {
        // Arrange
        var productId = new ProductId($"prod-{Guid.NewGuid():N}");
        await _client.PostAsJsonAsync("/dynamic-product-price/products", new DefineProductRequest(productId, "USB-C Hub", new(45.00m)), JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        var orderRequest = new PlaceOrderRequest([
            new OrderItemRequest(productId, new(45.00m), 2)
        ]);

        // Act
        var response = await _client.PostAsJsonAsync("/dynamic-product-price/orders", orderRequest, JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var orderResponse = await response.Content.ReadFromJsonAsync<OrderResponse>(JsonOptions, cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(orderResponse);
        Assert.NotEmpty(orderResponse.OrderId.Value); // Server-generated ID
        Assert.Equal(new(90.00m), orderResponse.TotalAmount);
    }

    /// <summary>
    /// Verifies that placing an order with a PREVIOUS price within the 10-minute grace period succeeds.
    /// </summary>
    [Fact]
    public async Task PlaceOrder_ShouldReturn201Created_WhenUsingPreviousPrice_Within10MinuteGracePeriod()
    {
        // Arrange
        var productId = new ProductId($"prod-{Guid.NewGuid():N}");
        // 1. Initial price: 100.00
        await _client.PostAsJsonAsync("/dynamic-product-price/products", new DefineProductRequest(productId, "Smart Desk Lamp", new(100.00m)), JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        // 2. Update price to 120.00 immediately after
        await _client.PutAsJsonAsync($"/dynamic-product-price/products/{productId.Value}/price", new ChangePriceRequest(new(120.00m)), JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        // 3. Customer submits order using the OLD price (100.00) displayed when they added item to cart
        var orderRequest = new PlaceOrderRequest([
            new OrderItemRequest(productId, new(100.00m), 1)
        ]);

        // Act
        var response = await _client.PostAsJsonAsync("/dynamic-product-price/orders", orderRequest, JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        // Assert: Succeeded because 100.00 is still valid within the grace period
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var orderResponse = await response.Content.ReadFromJsonAsync<OrderResponse>(JsonOptions, cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(orderResponse);
        Assert.Equal(new(100.00m), orderResponse.TotalAmount);
    }

    /// <summary>
    /// Verifies that placing an order with a price that was never set or is no longer valid returns HTTP 422 Unprocessable Entity.
    /// </summary>
    [Fact]
    public async Task PlaceOrder_ShouldReturn422UnprocessableEntity_WhenPriceIsInvalid()
    {
        // Arrange
        var productId = new ProductId($"prod-{Guid.NewGuid():N}");
        await _client.PostAsJsonAsync("/dynamic-product-price/products", new DefineProductRequest(productId, "Noise-Cancelling Headphones", new(250.00m)), JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        // Attempting to purchase at an unapproved price (e.g. 150.00)
        var orderRequest = new PlaceOrderRequest([
            new OrderItemRequest(productId, new(150.00m), 1)
        ]);

        // Act
        var response = await _client.PostAsJsonAsync("/dynamic-product-price/orders", orderRequest, JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal("urn:dynamic-product-price:error:price_no_longer_valid", problem.GetProperty("type").GetString());
    }

    /// <summary>
    /// Verifies that ordering a item with zero or negative quantity returns HTTP 422 Unprocessable Entity.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public async Task PlaceOrder_ShouldReturn422UnprocessableEntity_WhenQuantityIsInvalid(int invalidQuantity)
    {
        // Arrange
        var productId = new ProductId($"prod-{Guid.NewGuid():N}");
        await _client.PostAsJsonAsync("/dynamic-product-price/products", new DefineProductRequest(productId, "Webcam 1080p", new(60.00m)), JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        var orderRequest = new PlaceOrderRequest([
            new OrderItemRequest(productId, new(60.00m), invalidQuantity)
        ]);

        // Act
        var response = await _client.PostAsJsonAsync("/dynamic-product-price/orders", orderRequest, JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    #endregion

    #region Feature 3: Order Queries

    /// <summary>
    /// Verifies retrieving a single order by its server-assigned identifier via GET /dynamic-product-price/orders/{orderId}.
    /// </summary>
    [Fact]
    public async Task GetOrderById_ShouldReturn200OK_WithOrderDetails()
    {
        // Arrange
        var productId = new ProductId($"prod-{Guid.NewGuid():N}");
        await _client.PostAsJsonAsync("/dynamic-product-price/products", new DefineProductRequest(productId, "Ergonomic Chair", new(300.00m)), JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        var createOrderRes = await _client.PostAsJsonAsync("/dynamic-product-price/orders", new PlaceOrderRequest([
            new OrderItemRequest(productId, new(300.00m), 1)
        ]), JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        var createdOrder = await createOrderRes.Content.ReadFromJsonAsync<OrderResponse>(JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        // Act
        var response = await _client.GetAsync(new Uri($"/dynamic-product-price/orders/{createdOrder!.OrderId}", UriKind.Relative), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var orderView = await response.Content.ReadFromJsonAsync<OrderView>(JsonOptions, cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(orderView);
        Assert.Equal(createdOrder.OrderId, orderView.Id);
        Assert.Equal(new(300.00m), orderView.TotalAmount);
        Assert.Single(orderView.Items);
        Assert.Equal(productId, orderView.Items[0].ProductId);
    }

    /// <summary>
    /// Verifies retrieving all placed orders via GET /dynamic-product-price/orders.
    /// </summary>
    [Fact]
    public async Task GetAllOrders_ShouldReturn200OK_WithPlacedOrdersCollection()
    {
        // Arrange
        var productId = new ProductId($"prod-{Guid.NewGuid():N}");
        await _client.PostAsJsonAsync("/dynamic-product-price/products", new DefineProductRequest(productId, "Monitor Stand", new(40.00m)), JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        await _client.PostAsJsonAsync("/dynamic-product-price/orders", new PlaceOrderRequest([
            new OrderItemRequest(productId, new(40.00m), 1)
        ]), JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        // Act
        var response = await _client.GetAsync(new Uri("/dynamic-product-price/orders", UriKind.Relative), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var ordersView = await response.Content.ReadFromJsonAsync<OrdersView>(JsonOptions, cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(ordersView);
        Assert.NotEmpty(ordersView.Orders);
    }

    #endregion
}
