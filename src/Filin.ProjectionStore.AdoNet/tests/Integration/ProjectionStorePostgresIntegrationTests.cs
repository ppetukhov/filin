using Filin.Storage;

namespace Filin.ProjectionStore.AdoNet.Tests.Integration;

[Trait("Category", "Integration")]
public sealed class ProjectionStorePostgresIntegrationTests(ProjectionStorePostgresFixture fixture)
    : IClassFixture<ProjectionStorePostgresFixture>
{
    static readonly DateTimeOffset Timestamp =
        new(2026, 1, 2, 3, 4, 5, 123, TimeSpan.FromHours(3));

    static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task SaveAndLoad_RoundTripsPayloadIdentityPositionAndUtcTimestamp()
    {
        await using var host = await ProjectionStoreTestHost.StartAsync(fixture);
        var id = NewId("round-trip");
        var payload = new ProjectionTestPayload(
            "Привет, мир",
            7,
            new string('x', 6000) + "\n\"quoted\"");
        var original = NewProjection(id, 42, payload, Timestamp);

        await host.Store.SaveAsync(original, Token);
        var loaded = await host.Store.LoadAsync(id, Token);

        Assert.NotNull(loaded);
        Assert.Equal(original.Id, loaded.Id);
        Assert.Equal(original.Position, loaded.Position);
        Assert.Equal(Timestamp.ToUniversalTime(), loaded.Timestamp.ToUniversalTime());
        Assert.Equal(TimeSpan.Zero, loaded.Timestamp.Offset);
        Assert.Equal(payload, Assert.IsType<ProjectionTestPayload>(loaded.Payload));
    }

    [Fact]
    public async Task SaveAndLoad_DefaultKey_RoundTrips()
    {
        await using var host = await ProjectionStoreTestHost.StartAsync(fixture);
        var id = NewId();
        var payload = new ProjectionTestPayload("default-key", 1);
        var original = NewProjection(id, 3, payload);

        await host.Store.SaveAsync(original, Token);
        var loaded = await host.Store.LoadAsync(id, Token);

        Assert.NotNull(loaded);
        Assert.Equal(id, loaded.Id);
        Assert.Equal(payload, Assert.IsType<ProjectionTestPayload>(loaded.Payload));
    }

    [Fact]
    public async Task LoadAndClear_WhenProjectionDoesNotExist_AreNoOps()
    {
        await using var host = await ProjectionStoreTestHost.StartAsync(fixture);
        var id = NewId("missing");

        Assert.Null(await host.Store.LoadAsync(id, Token));

        await host.Store.ClearAsync(id, new EventPosition(100), Token);

        Assert.Null(await host.Store.LoadAsync(id, Token));
    }

    [Fact]
    public async Task SaveAndClear_RespectsPositionOrderingAndPayloadGuard()
    {
        await using var host = await ProjectionStoreTestHost.StartAsync(fixture);
        var id = NewId("guards");

        await host.Store.SaveAsync(NewProjection(id, 10, new ProjectionTestPayload("first", 1)), Token);
        await host.Store.SaveAsync(NewProjection(id, 5, new ProjectionTestPayload("stale", 2)), Token);
        await host.Store.SaveAsync(NewProjection(id, 10, new ProjectionTestPayload("same-position", 3)), Token);

        var loaded = await host.Store.LoadAsync(id, Token);
        Assert.NotNull(loaded);
        Assert.Equal(new EventPosition(10), loaded.Position);
        Assert.Equal("first", Assert.IsType<ProjectionTestPayload>(loaded.Payload).Name);

        await host.Store.SaveAsync(NewProjection(id, 11, new ProjectionTestPayload("newer", 4)), Token);

        await host.Store.ClearAsync(id, new EventPosition(9), Token);
        loaded = await host.Store.LoadAsync(id, Token);
        Assert.NotNull(loaded);
        Assert.Equal("newer", Assert.IsType<ProjectionTestPayload>(loaded.Payload).Name);

        await host.Store.ClearAsync(id, new EventPosition(11), Token);
        Assert.Null(await host.Store.LoadAsync(id, Token));

        await host.Store.SaveAsync(NewProjection(id, 10, new ProjectionTestPayload("older-after-clear", 5)), Token);
        Assert.Null(await host.Store.LoadAsync(id, Token));

        await host.Store.SaveAsync(NewProjection(id, 11, new ProjectionTestPayload("restored", 6)), Token);
        loaded = await host.Store.LoadAsync(id, Token);
        Assert.NotNull(loaded);
        Assert.Equal(new EventPosition(11), loaded.Position);
        Assert.Equal("restored", Assert.IsType<ProjectionTestPayload>(loaded.Payload).Name);

        await host.Store.ClearAsync(id, new EventPosition(100), Token);
        Assert.Null(await host.Store.LoadAsync(id, Token));

        await host.Store.SaveAsync(NewProjection(id, 11, new ProjectionTestPayload("restored-again", 7)), Token);
        loaded = await host.Store.LoadAsync(id, Token);
        Assert.NotNull(loaded);
        Assert.Equal("restored-again", Assert.IsType<ProjectionTestPayload>(loaded.Payload).Name);
    }

    [Fact]
    public async Task SaveBatch_InsertsUpdatesAndSkipsStaleItems()
    {
        await using var host = await ProjectionStoreTestHost.StartAsync(fixture);
        var existingUpdatedId = NewId("updated");
        var existingStaleId = NewId("stale");
        var insertedId = NewId("inserted");

        await host.Store.SaveAsync(
            NewProjection(existingUpdatedId, 10, new ProjectionTestPayload("before-update", 1)),
            Token);
        await host.Store.SaveAsync(
            NewProjection(existingStaleId, 8, new ProjectionTestPayload("before-stale", 2)),
            Token);

        await host.Store.SaveAsync(
            [
                NewProjection(existingUpdatedId, 12, new ProjectionTestPayload("after-update", 3)),
                NewProjection(existingStaleId, 7, new ProjectionTestPayload("after-stale", 4)),
                NewProjection(insertedId, 9, new ProjectionTestPayload("inserted", 5))
            ],
            Token);

        await AssertProjectionAsync(host, existingUpdatedId, 12, "after-update");
        await AssertProjectionAsync(host, existingStaleId, 8, "before-stale");
        await AssertProjectionAsync(host, insertedId, 9, "inserted");

        await host.Store.SaveAsync([], Token);

        await AssertProjectionAsync(host, existingUpdatedId, 12, "after-update");
        await AssertProjectionAsync(host, existingStaleId, 8, "before-stale");
        await AssertProjectionAsync(host, insertedId, 9, "inserted");
    }

    [Fact]
    public async Task SaveBatch_WhenProjectionAppearsMultipleTimes_KeepsHighestPositionAndSingleRow()
    {
        await using var host = await ProjectionStoreTestHost.StartAsync(fixture);
        var id = NewId("duplicate-in-batch");

        await host.Store.SaveAsync(
            [
                NewProjection(id, 4, new ProjectionTestPayload("position-4", 4)),
                NewProjection(id, 10, new ProjectionTestPayload("position-10", 10)),
                NewProjection(id, 7, new ProjectionTestPayload("position-7", 7))
            ],
            Token);

        await AssertProjectionAsync(host, id, 10, "position-10");
        Assert.Equal(1L, await CountRowsAsync(id, Token));
    }

    [Fact]
    public async Task SaveAndLoad_IsolatesProjectionByProjectorAndKey()
    {
        await using var host = await ProjectionStoreTestHost.StartAsync(fixture);
        var sharedKey = NewId("shared", IntegrationProjectionTypes.TestProjector);
        var sameKeyOtherProjector = NewId("shared", IntegrationProjectionTypes.OtherProjector);
        var otherKey = NewId("other", IntegrationProjectionTypes.TestProjector);
        var defaultKey = NewId(null, IntegrationProjectionTypes.TestProjector);

        await host.Store.SaveAsync(NewProjection(sharedKey, 1, new ProjectionTestPayload("shared", 1)), Token);
        await host.Store.SaveAsync(NewProjection(sameKeyOtherProjector, 2, new ProjectionTestPayload("other-projector", 2)), Token);
        await host.Store.SaveAsync(NewProjection(otherKey, 3, new ProjectionTestPayload("other-key", 3)), Token);
        await host.Store.SaveAsync(NewProjection(defaultKey, 4, new ProjectionTestPayload("default-key", 4)), Token);

        await AssertProjectionAsync(host, sharedKey, 1, "shared");
        await AssertProjectionAsync(host, sameKeyOtherProjector, 2, "other-projector");
        await AssertProjectionAsync(host, otherKey, 3, "other-key");
        await AssertProjectionAsync(host, defaultKey, 4, "default-key");

        await host.Store.ClearAsync(sharedKey, new EventPosition(100), Token);

        Assert.Null(await host.Store.LoadAsync(sharedKey, Token));
        await AssertProjectionAsync(host, sameKeyOtherProjector, 2, "other-projector");
        await AssertProjectionAsync(host, otherKey, 3, "other-key");
        await AssertProjectionAsync(host, defaultKey, 4, "default-key");
    }

    [Fact]
    public async Task Save_ConcurrentUpdates_KeepSingleRowWithHighestPosition()
    {
        await using var host = await ProjectionStoreTestHost.StartAsync(fixture);
        var id = NewId("concurrent");

        var tasks = Enumerable.Range(1, 20)
            .Select(position => host.Store.SaveAsync(
                NewProjection(id, (ulong)position, new ProjectionTestPayload($"value-{position}", position)),
                Token))
            .ToArray();

        await Task.WhenAll(tasks);

        var loaded = await host.Store.LoadAsync(id, Token);
        Assert.NotNull(loaded);
        Assert.Equal(new EventPosition(20), loaded.Position);
        Assert.Equal("value-20", Assert.IsType<ProjectionTestPayload>(loaded.Payload).Name);
        Assert.Equal(1L, await CountRowsAsync(id, Token));
    }

    [Fact]
    public async Task SaveBatch_ConcurrentUpdates_KeepSingleRowWithHighestPosition()
    {
        await using var host = await ProjectionStoreTestHost.StartAsync(fixture);
        var id = NewId("concurrent-batch");

        var tasks = Enumerable.Range(1, 16)
            .Select(position => host.Store.SaveAsync(
                [
                    NewProjection(
                        id,
                        (ulong)position,
                        new ProjectionTestPayload($"batch-value-{position}", position))
                ],
                Token))
            .ToArray();

        await Task.WhenAll(tasks);

        await AssertProjectionAsync(host, id, 16, "batch-value-16");
        Assert.Equal(1L, await CountRowsAsync(id, Token));
    }

    static ProjectionId NewId(string? key = null, ProjectorId? projectorId = null) =>
        new(projectorId ?? IntegrationProjectionTypes.TestProjector, key is null ? default : new IdSpan(key));

    static Projection NewProjection(
        ProjectionId id,
        ulong position,
        object payload,
        DateTimeOffset? timestamp = null) => new()
        {
            Id = id,
            Position = new EventPosition(position),
            Timestamp = timestamp ?? Timestamp,
            Payload = payload
        };

    static async Task AssertProjectionAsync(
        ProjectionStoreTestHost host,
        ProjectionId id,
        ulong expectedPosition,
        string expectedName)
    {
        var loaded = await host.Store.LoadAsync(id, Token);

        Assert.NotNull(loaded);
        Assert.Equal(id, loaded.Id);
        Assert.Equal(new EventPosition(expectedPosition), loaded.Position);
        Assert.Equal(expectedName, Assert.IsType<ProjectionTestPayload>(loaded.Payload).Name);
    }

    async Task<long> CountRowsAsync(ProjectionId id, CancellationToken cancellationToken)
    {
        await using var connection = await fixture.AdminDataSource.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT count(*)
            FROM projection_store.projections
            WHERE id_hash = $1
              AND type_hash = $2
              AND id_name = $3
              AND type_name = $4
            """;
        _ = command.Parameters.AddWithValue((long)id.Key.Hash);
        _ = command.Parameters.AddWithValue((long)id.ProjectorId.Hash);
        _ = command.Parameters.AddWithValue(id.Key.Value);
        _ = command.Parameters.AddWithValue(id.ProjectorId.Value);

        return (long)(await command.ExecuteScalarAsync(cancellationToken))!;
    }
}
