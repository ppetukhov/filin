using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

using InvoiceNumber.ReadModels;

using Playground.Web.Tests;

using ValueObjects;

namespace InvoiceNumber.Tests;

/// <summary>
/// Integration tests verifying end-to-end API workflows and gapless sequence number generation for the Invoice Number domain.
/// </summary>
/// <param name="factory">The WebApplicationFactory or DockerComposeFixture for the test web server.</param>
[Trait("Category", "Integration")]
public sealed class InvoiceNumberIntegrationTests(DockerComposeFixture factory) : IClassFixture<DockerComposeFixture>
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

    #region Feature 1: Monotonic & Gapless Number Generation

    /// <summary>
    /// Verifies that sequential invoice creation within the same series allocates strictly monotonic, gapless numbers (1, 2, 3...).
    /// </summary>
    [Fact]
    public async Task CreateInvoice_ShouldAssignMonotonicGaplessNumbers_WithinSameSeries()
    {
        // Arrange
        var seriesId = new SeriesId($"series-seq-{Guid.NewGuid():N}");

        // Act 1: Create 1st invoice
        var res1 = await CreateInvoiceAsync(seriesId, "Acme Corp", 100.00m);
        Assert.Equal(HttpStatusCode.Created, res1.StatusCode);
        var inv1 = await res1.Content.ReadFromJsonAsync<InvoiceResponse>(JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        // Act 2: Create 2nd invoice
        var res2 = await CreateInvoiceAsync(seriesId, "Beta LLC", 250.50m);
        Assert.Equal(HttpStatusCode.Created, res2.StatusCode);
        var inv2 = await res2.Content.ReadFromJsonAsync<InvoiceResponse>(JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        // Act 3: Create 3rd invoice
        var res3 = await CreateInvoiceAsync(seriesId, "Gamma Inc", 500.00m);
        Assert.Equal(HttpStatusCode.Created, res3.StatusCode);
        var inv3 = await res3.Content.ReadFromJsonAsync<InvoiceResponse>(JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.NotNull(inv1);
        Assert.NotNull(inv2);
        Assert.NotNull(inv3);

        Assert.Equal(1, inv1.Number);
        Assert.Equal($"{seriesId.Value}-000001", inv1.FormattedNumber);

        Assert.Equal(2, inv2.Number);
        Assert.Equal($"{seriesId.Value}-000002", inv2.FormattedNumber);

        Assert.Equal(3, inv3.Number);
        Assert.Equal($"{seriesId.Value}-000003", inv3.FormattedNumber);
    }

    /// <summary>
    /// Verifies that different sequence series maintain independent numbering streams starting from 1.
    /// </summary>
    [Fact]
    public async Task CreateInvoice_ShouldMaintainIndependentSequenceStreams_ForDifferentSeries()
    {
        // Arrange
        var seriesUs = new SeriesId($"series-us-{Guid.NewGuid():N}");
        var seriesEu = new SeriesId($"series-eu-{Guid.NewGuid():N}");

        // Act & Assert 1: First invoice in US series gets number 1
        var resUs1 = await CreateInvoiceAsync(seriesUs, "US Customer 1", 150.00m);
        var invUs1 = await resUs1.Content.ReadFromJsonAsync<InvoiceResponse>(JsonOptions, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(1, invUs1!.Number);

        // Act & Assert 2: First invoice in EU series gets number 1 (independent stream)
        var resEu1 = await CreateInvoiceAsync(seriesEu, "EU Customer 1", 300.00m);
        var invEu1 = await resEu1.Content.ReadFromJsonAsync<InvoiceResponse>(JsonOptions, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(1, invEu1!.Number);

        // Act & Assert 3: Second invoice in US series gets number 2
        var resUs2 = await CreateInvoiceAsync(seriesUs, "US Customer 2", 450.00m);
        var invUs2 = await resUs2.Content.ReadFromJsonAsync<InvoiceResponse>(JsonOptions, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(2, invUs2!.Number);
    }

    #endregion

    #region Feature 2: Validation Invariants & Duplicate Prevention

    /// <summary>
    /// Verifies that attempting to create an invoice with an already existing InvoiceId returns HTTP 422 Unprocessable Entity.
    /// </summary>
    [Fact]
    public async Task CreateInvoice_ShouldReturn422UnprocessableEntity_WhenInvoiceIdAlreadyExists()
    {
        // Arrange
        var seriesId = new SeriesId($"series-dup-{Guid.NewGuid():N}");
        var duplicateInvoiceId = new InvoiceId($"inv-dup-{Guid.NewGuid():N}");

        var request1 = new CreateInvoiceRequest(duplicateInvoiceId, seriesId, "First Attempt", 100.00m);
        var response1 = await _client.PostAsJsonAsync("/invoice-number/invoices", request1, JsonOptions, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, response1.StatusCode);

        // Act: Attempt to create another invoice with the exact same InvoiceId
        var request2 = new CreateInvoiceRequest(duplicateInvoiceId, seriesId, "Second Attempt", 200.00m);
        var response2 = await _client.PostAsJsonAsync("/invoice-number/invoices", request2, JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        // Assert (RFC 7807 ProblemDetails)
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response2.StatusCode);

        var problem = await response2.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal("urn:invoice-number:error:invoice_already_exists", problem.GetProperty("type").GetString());
    }

    /// <summary>
    /// Verifies that creating an invoice with zero or negative amount returns HTTP 422 Unprocessable Entity.
    /// </summary>
    [Theory]
    [InlineData(0.00)]
    [InlineData(-50.00)]
    public async Task CreateInvoice_ShouldReturn422UnprocessableEntity_WhenAmountIsZeroOrNegative(decimal invalidAmount)
    {
        // Arrange
        var seriesId = new SeriesId($"series-val-{Guid.NewGuid():N}");
        var request = new CreateInvoiceRequest(null, seriesId, "Invalid Amount Corp", invalidAmount);

        // Act
        var response = await _client.PostAsJsonAsync("/invoice-number/invoices", request, JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    #endregion

    #region Feature 3: Read Models & Queries

    /// <summary>
    /// Verifies fetching a single invoice by its identifier via GET /invoice-number/invoices/{invoiceId}.
    /// </summary>
    [Fact]
    public async Task GetInvoiceById_ShouldReturn200OK_WithCorrectInvoiceDetails()
    {
        // Arrange
        var seriesId = new SeriesId($"series-get-{Guid.NewGuid():N}");
        var createRes = await CreateInvoiceAsync(seriesId, "Query Target Client", 777.00m);
        var createdInvoice = await createRes.Content.ReadFromJsonAsync<InvoiceResponse>(JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        // Act
        var response = await _client.GetAsync(new Uri($"/invoice-number/invoices/{createdInvoice!.InvoiceId.Value}", UriKind.Relative), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var view = await response.Content.ReadFromJsonAsync<InvoiceView>(JsonOptions, cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(view);
        Assert.Equal(createdInvoice.InvoiceId, view.Id);
        Assert.Equal(seriesId, view.SeriesId);
        Assert.Equal(createdInvoice.Number, view.Number);
        Assert.Equal("Query Target Client", view.CustomerName);
        Assert.Equal(777.00m, view.Amount);
    }

    /// <summary>
    /// Verifies retrieving all issued invoices via GET /invoice-number/invoices.
    /// </summary>
    [Fact]
    public async Task GetAllInvoices_ShouldReturn200OK_ContainingIssuedInvoices()
    {
        // Arrange
        var seriesId = new SeriesId($"series-all-{Guid.NewGuid():N}");
        await CreateInvoiceAsync(seriesId, "Client A", 100.00m);
        await CreateInvoiceAsync(seriesId, "Client B", 200.00m);

        // Act
        var response = await _client.GetAsync(new Uri("/invoice-number/invoices", UriKind.Relative), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var view = await response.Content.ReadFromJsonAsync<InvoicesView>(JsonOptions, cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(view);
        Assert.NotEmpty(view.Invoices);
    }

    #endregion

    #region Helper Methods

    Task<HttpResponseMessage> CreateInvoiceAsync(SeriesId seriesId, string customerName, decimal amount)
    {
        var request = new CreateInvoiceRequest(null, seriesId, customerName, amount);
        return _client.PostAsJsonAsync("/invoice-number/invoices", request, JsonOptions);
    }

    #endregion
}
