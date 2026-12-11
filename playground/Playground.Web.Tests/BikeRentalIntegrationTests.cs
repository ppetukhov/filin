using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

using BikeRental.ReadModels;

using Playground.Web.Tests;

using ValueObjects;

namespace BikeRental.Tests;

/// <summary>
/// Integration tests verifying end-to-end API workflows and business rule invariants for the Bike Rental domain.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="BikeRentalIntegrationTests"/> class.
/// </remarks>
/// <param name="factory">The WebApplicationFactory fixture for the test server.</param>
[Trait("Category", "Integration")]
public sealed class BikeRentalIntegrationTests(DockerComposeFixture factory) : IClassFixture<DockerComposeFixture>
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

    #region Feature 1: Bike Lifecycle

    [Fact]
    public async Task AddBike_ShouldReturn201CreatedWithLocationHeader_WhenBikeIsNew()
    {
        // Arrange
        var bikeId = new BikeId($"bike-lifecycle-{Guid.NewGuid():N}");
        var request = new AddBikeRequest(bikeId);

        // Act
        var response = await _client.PostAsJsonAsync("/bike-rental/bikes", request, JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.Contains($"/bike-rental/bikes/{bikeId.Value}", response.Headers.Location.ToString(), StringComparison.Ordinal);

        var bikeResponse = await response.Content.ReadFromJsonAsync<BikeResponse>(JsonOptions, cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(bikeResponse);
        Assert.Equal(bikeId, bikeResponse.BikeId);
        Assert.Equal(BikeStatus.Available, bikeResponse.Status);
        Assert.Null(bikeResponse.CurrentMemberId);
    }

    [Fact]
    public async Task SendToRepairAndCompleteRepair_ShouldTransitionStatusCorrectly()
    {
        // Arrange
        var bikeId = await CreateAvailableBikeAsync("bike-repair");

        // Act 1: Send bike to repair
        var repairResponse = await _client.PostAsync(new Uri($"/bike-rental/bikes/{bikeId.Value}/send-to-repair", UriKind.Relative), null, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, repairResponse.StatusCode);

        // Assert 1: Verify status is InRepair
        var bikeInRepair = await GetBikeAsync(bikeId);
        Assert.Equal(BikeStatus.InRepair, bikeInRepair.Status);

        // Act 2: Complete repair
        var completeResponse = await _client.PostAsync(new Uri($"/bike-rental/bikes/{bikeId.Value}/repair", UriKind.Relative), null, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, completeResponse.StatusCode);

        // Assert 2: Verify status returns to Available
        var bikeRepaired = await GetBikeAsync(bikeId);
        Assert.Equal(BikeStatus.Available, bikeRepaired.Status);
    }

    [Fact]
    public async Task RepairBike_ShouldReturn422UnprocessableEntity_WhenBikeIsNotInRepair()
    {
        // Arrange
        var bikeId = await CreateAvailableBikeAsync("bike-not-in-repair");

        // Act: Attempt to repair an available bike
        var response = await _client.PostAsync(new Uri($"/bike-rental/bikes/{bikeId.Value}/repair", UriKind.Relative), null, TestContext.Current.CancellationToken);

        // Assert: RFC 7807 ProblemDetails response
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal("urn:bike-rental:error:bike_not_in_repair", problem.GetProperty("type").GetString());
    }

    #endregion

    #region Feature 2: Rentals per Member & Ownership Validation

    [Fact]
    public async Task RentBike_ShouldAllowUpToTwoActiveRentalsPerMember()
    {
        // Arrange
        var memberId = new MemberId($"member-{Guid.NewGuid():N}");
        var bike1 = await CreateAvailableBikeAsync("bike-limit-1");
        var bike2 = await CreateAvailableBikeAsync("bike-limit-2");
        var bike3 = await CreateAvailableBikeAsync("bike-limit-3");

        // Act 1: Rent first bike
        var rent1 = await RentBikeAsync(bike1, memberId);
        Assert.Equal(HttpStatusCode.Created, rent1.StatusCode);

        // Act 2: Rent second bike
        var rent2 = await RentBikeAsync(bike2, memberId);
        Assert.Equal(HttpStatusCode.Created, rent2.StatusCode);

        // Act 3: Attempt to rent third bike (exceeding maximum limit of 2)
        var rent3 = await RentBikeAsync(bike3, memberId);

        // Assert: 422 Unprocessable Entity
        Assert.Equal(HttpStatusCode.UnprocessableEntity, rent3.StatusCode);

        var problem = await rent3.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal("urn:bike-rental:error:member_rental_limit_reached", problem.GetProperty("type").GetString());
    }

    [Fact]
    public async Task RentBike_ShouldReturn422UnprocessableEntity_WhenBikeIsAlreadyRented()
    {
        // Arrange
        var bikeId = await CreateAvailableBikeAsync("bike-already-rented");
        var member1 = new MemberId($"member-1-{Guid.NewGuid():N}");
        var member2 = new MemberId($"member-2-{Guid.NewGuid():N}");

        // Member 1 rents the bike
        var rentResponse = await RentBikeAsync(bikeId, member1);
        Assert.Equal(HttpStatusCode.Created, rentResponse.StatusCode);

        // Act: Member 2 tries to rent the same bike
        var duplicateRent = await RentBikeAsync(bikeId, member2);

        // Assert
        Assert.Equal(HttpStatusCode.UnprocessableEntity, duplicateRent.StatusCode);

        var problem = await duplicateRent.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal("urn:bike-rental:error:bike_not_available", problem.GetProperty("type").GetString());
    }

    [Fact]
    public async Task ReturnBike_ShouldReturn422UnprocessableEntity_WhenReturnedByDifferentMember()
    {
        // Arrange
        var bikeId = await CreateAvailableBikeAsync("bike-wrong-member");
        var ownerMember = new MemberId($"owner-{Guid.NewGuid():N}");
        var otherMember = new MemberId($"other-{Guid.NewGuid():N}");

        await RentBikeAsync(bikeId, ownerMember);

        // Act: Other member tries to return the bike
        var returnReq = new ReturnBikeRequest(otherMember, Damaged: false);
        var returnResponse = await _client.PostAsJsonAsync($"/bike-rental/bikes/{bikeId.Value}/return", returnReq, JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.UnprocessableEntity, returnResponse.StatusCode);

        var problem = await returnResponse.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal("urn:bike-rental:error:bike_rented_by_another_member", problem.GetProperty("type").GetString());
    }

    #endregion

    #region Feature 3: Damaged Returns (Atomic Multi-Event)

    [Fact]
    public async Task ReturnBike_ShouldAtomicallyTransitionToInRepair_WhenReturnedDamaged()
    {
        // Arrange
        var bikeId = await CreateAvailableBikeAsync("bike-damaged");
        var memberId = new MemberId($"member-damaged-{Guid.NewGuid():N}");

        await RentBikeAsync(bikeId, memberId);

        // Act: Return bike marked as damaged
        var returnReq = new ReturnBikeRequest(memberId, Damaged: true);
        var response = await _client.PostAsJsonAsync($"/bike-rental/bikes/{bikeId.Value}/return", returnReq, JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        // Assert 1: Response confirms InRepair status
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var returnResult = await response.Content.ReadFromJsonAsync<ReturnResponse>(JsonOptions, cancellationToken: TestContext.Current.CancellationToken);

        Assert.NotNull(returnResult);
        Assert.True(returnResult.Damaged);
        Assert.Equal(BikeStatus.InRepair, returnResult.Status);

        // Assert 2: Read Model reflects InRepair status
        var updatedBike = await GetBikeAsync(bikeId);
        Assert.Equal(BikeStatus.InRepair, updatedBike.Status);
        Assert.Null(updatedBike.CurrentMemberId);
    }

    #endregion

    #region Helpers

    async Task<BikeId> CreateAvailableBikeAsync(string prefix)
    {
        var bikeId = new BikeId($"{prefix}-{Guid.NewGuid():N}");
        var request = new AddBikeRequest(bikeId);

        var response = await _client.PostAsJsonAsync("/bike-rental/bikes", request, JsonOptions);
        response.EnsureSuccessStatusCode();

        return bikeId;
    }

    Task<HttpResponseMessage> RentBikeAsync(BikeId bikeId, MemberId memberId)
    {
        var request = new RentBikeRequest(memberId);
        return _client.PostAsJsonAsync($"/bike-rental/bikes/{bikeId.Value}/rent", request, JsonOptions);
    }

    async Task<BikeView> GetBikeAsync(BikeId bikeId)
    {
        var response = await _client.GetAsync(new Uri($"/bike-rental/bikes/{bikeId.Value}", UriKind.Relative));
        response.EnsureSuccessStatusCode();

        var bike = await response.Content.ReadFromJsonAsync<BikeView>(JsonOptions);
        return bike!;
    }

    #endregion
}
