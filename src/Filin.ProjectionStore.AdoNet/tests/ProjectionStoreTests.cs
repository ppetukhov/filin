using System.Data;
using System.Data.Common;

using Filin.Configuration;
using Filin.ProjectionStore.AdoNet.Tests.Internal;
using Filin.Storage;

using Microsoft.Extensions.Options;

using Moq;

namespace Filin.ProjectionStore.AdoNet.Tests;

public class ProjectionStoreTests
{
    static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task SaveAsync_SingleNullProjection_ShouldThrowArgumentNullException()
    {
        var options = Options.Create(new ProjectionStoreAdoNetOptions
        {
            StorageSerializer = Mock.Of<IStorageSerializer>(),
            DataSource = Mock.Of<DbDataSource>()
        });
        var store = new ProjectionStore(options, Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance);

        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            store.SaveAsync((Projection)null!, CancellationToken.None));
    }

    [Fact]
    public async Task SaveAsync_BatchNullProjections_ShouldThrowArgumentNullException()
    {
        var options = Options.Create(new ProjectionStoreAdoNetOptions
        {
            StorageSerializer = Mock.Of<IStorageSerializer>(),
            DataSource = Mock.Of<DbDataSource>()
        });
        var store = new ProjectionStore(options, Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory.Instance);

        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            store.SaveAsync((IEnumerable<Projection>)null!, CancellationToken.None));
    }

    [Fact]
    public async Task LoadAsync_WhenProjectionExists_ReturnsProjectionAndCachesQueries()
    {
        using var context = new ProjectionStoreTestContext();
        var id = ProjectionStoreTestContext.CreateId();
        var timestamp = new DateTime(2026, 1, 2, 0, 4, 5, DateTimeKind.Utc);
        var payload = new TestProjectionPayload("loaded", 7);
        var token = Token;

        context.SetLoadResult(42, timestamp, [4, 5, 6]);
        context.Serializer.DeserializeHandler = (type, data) =>
        {
            Assert.Equal(typeof(TestProjectionPayload), type);
            Assert.Equal([4, 5, 6], data);
            return payload;
        };

        var projection = await context.Store.LoadAsync(id, token);

        Assert.NotNull(projection);
        Assert.Equal(id, projection.Id);
        Assert.Equal(new EventPosition(42), projection.Position);
        Assert.Equal(timestamp, projection.Timestamp.UtcDateTime);
        Assert.Equal(TimeSpan.Zero, projection.Timestamp.Offset);
        Assert.Same(payload, projection.Payload);

        Assert.Equal(2, context.Commands.Count);
        var readCommand = context.Commands[1];
        Assert.Equal(ProjectionStoreTestContext.ReadQuery, readCommand.CommandText);
        Assert.Equal(
            CommandBehavior.SingleRow | CommandBehavior.SingleResult,
            Assert.Single(readCommand.ReaderBehaviors));
        Assert.Equal(token, Assert.Single(readCommand.ReaderTokens));
        Assert.All(context.DataSource.OpenTokens, openToken => Assert.Equal(token, openToken));

        var parameters = GetParameters(readCommand);
        Assert.Equal((long)id.Key.Hash, Assert.IsType<long>(parameters["@id_hash"]));
        Assert.Equal(id.Key.Value, Assert.IsType<string>(parameters["@id_name"]));
        Assert.Equal((long)id.ProjectorId.Hash, Assert.IsType<long>(parameters["@type_hash"]));
        Assert.Equal(id.ProjectorId.Value, Assert.IsType<string>(parameters["@type_name"]));

        _ = await context.Store.LoadAsync(id, token);

        Assert.Equal(3, context.Commands.Count);
        Assert.Single(context.Commands, command => command.CommandText.Contains("Filin_query", StringComparison.Ordinal));
        Assert.Equal(2, context.Serializer.DeserializeCalls.Count);
    }

    [Fact]
    public async Task LoadAsync_WhenProjectionDoesNotExist_ReturnsNull()
    {
        using var context = new ProjectionStoreTestContext();
        var id = ProjectionStoreTestContext.CreateId();

        var projection = await context.Store.LoadAsync(id, Token);

        Assert.Null(projection);
        Assert.Empty(context.Serializer.DeserializeCalls);
        Assert.Equal(2, context.Commands.Count);
    }

    [Fact]
    public async Task LoadAsync_WhenProjectorTypeIsNotRegistered_ThrowsProjectionStoreException()
    {
        using var loggerFactory = new TestLoggerFactory();
        using var context = new ProjectionStoreTestContext(
            options => options.ProjectionTypes.Clear(),
            loggerFactory);
        var id = ProjectionStoreTestContext.CreateId();
        context.SetLoadResult(1, DateTime.UtcNow, [1]);

        var exception = await Assert.ThrowsAsync<ProjectionStoreException>(() =>
            context.Store.LoadAsync(id, Token));

        Assert.Equal(id.ProjectorId, Assert.IsType<ProjectorId>(exception.Data[nameof(ProjectionId.ProjectorId)]));
        Assert.Empty(context.Serializer.DeserializeCalls);
        Assert.Contains(
            loggerFactory.Entries,
            entry => entry.EventId.Id == (int)ProjectionStoreCode.NoDeserializer && ReferenceEquals(entry.Exception, exception));
        Assert.DoesNotContain(loggerFactory.Entries, entry => entry.EventId.Id == (int)ProjectionStoreCode.StateReadError);
    }

    [Fact]
    public async Task LoadAsync_WhenQueryFails_LogsAndRethrowsOriginalException()
    {
        using var loggerFactory = new TestLoggerFactory();
        using var context = new ProjectionStoreTestContext(loggerFactory: loggerFactory);
        var failure = new InvalidOperationException("read failed");
        context.ReaderFailure = failure;

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            context.Store.LoadAsync(ProjectionStoreTestContext.CreateId(), Token));

        Assert.Same(failure, exception);
        Assert.Contains(
            loggerFactory.Entries,
            entry => entry.EventId.Id == (int)ProjectionStoreCode.StateReadError && ReferenceEquals(entry.Exception, failure));
    }

    [Fact]
    public async Task LoadAsync_WhenInitializationFails_DoesNotCacheFailure()
    {
        using var context = new ProjectionStoreTestContext();
        var attempts = 0;
        context.DataSource.ReaderHandler = (command, _, cancellationToken) =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (command.CommandText.Contains("Filin_query", StringComparison.Ordinal))
            {
                attempts++;
                return attempts == 1
                    ? Task.FromException<DbDataReader>(new InvalidOperationException("init failed"))
                    : Task.FromResult<DbDataReader>(ProjectionStoreTestContext.CreateQueryReader());
            }

            return Task.FromResult<DbDataReader>(new TestDbDataReader(ProjectionStoreTestContext.LoadColumns, []));
        };

        _ = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            context.Store.LoadAsync(ProjectionStoreTestContext.CreateId(), Token));

        var projection = await context.Store.LoadAsync(ProjectionStoreTestContext.CreateId(), Token);

        Assert.Null(projection);
        Assert.Equal(2, attempts);
        Assert.Equal(3, context.Commands.Count);
    }

    [Fact]
    public async Task SaveAsync_Single_WritesExpectedCommandAndParameters()
    {
        using var context = new ProjectionStoreTestContext();
        var id = ProjectionStoreTestContext.CreateId("order-1");
        var payload = new TestProjectionPayload("saved", 5);
        var timestamp = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.FromHours(3));
        var projection = ProjectionStoreTestContext.CreateProjection(id, 42, payload, timestamp);
        var token = Token;
        context.Serializer.SerializedBytes = [9, 8, 7];

        await context.Store.SaveAsync(projection, token);

        var command = context.LastCommand;
        Assert.Equal(ProjectionStoreTestContext.UpsertQuery, command.CommandText);
        Assert.True(command.WasNonQueryExecuted);
        Assert.Equal(token, Assert.Single(command.NonQueryTokens));
        Assert.Same(payload, Assert.Single(context.Serializer.SerializedInputs));

        var parameters = GetParameters(command);
        Assert.Equal((long)id.Key.Hash, Assert.IsType<long>(parameters["@id_hash"]));
        Assert.Equal("order-1", Assert.IsType<string>(parameters["@id_name"]));
        Assert.Equal((long)id.ProjectorId.Hash, Assert.IsType<long>(parameters["@type_hash"]));
        Assert.Equal(id.ProjectorId.Value, Assert.IsType<string>(parameters["@type_name"]));
        Assert.Equal(42L, Assert.IsType<long>(parameters["@position"]));
        Assert.Equal(timestamp.ToUniversalTime(), Assert.IsType<DateTimeOffset>(parameters["@timestamp_utc"]));
        Assert.Equal([9, 8, 7], Assert.IsType<byte[]>(parameters["@payload"]));
        Assert.Equal(7, parameters.Count);
    }

    [Fact]
    public async Task SaveAsync_SingleWithDefaultKey_WritesEmptyIdName()
    {
        using var context = new ProjectionStoreTestContext();
        var id = ProjectionStoreTestContext.CreateDefaultKeyId();
        var projection = ProjectionStoreTestContext.CreateProjection(
            id,
            1,
            new TestProjectionPayload("default-key", 1));

        await context.Store.SaveAsync(projection, Token);

        var parameters = GetParameters(context.LastCommand);
        Assert.Equal(string.Empty, Assert.IsType<string>(parameters["@id_name"]));
    }

    [Fact]
    public async Task SaveAsync_SingleWhenWriteFails_LogsAndRethrows()
    {
        using var loggerFactory = new TestLoggerFactory();
        using var context = new ProjectionStoreTestContext(loggerFactory: loggerFactory);
        var failure = new InvalidOperationException("write failed");
        context.NonQueryFailure = failure;
        var projection = ProjectionStoreTestContext.CreateProjection(
            ProjectionStoreTestContext.CreateId(),
            10,
            new TestProjectionPayload("failed", 1));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            context.Store.SaveAsync(projection, Token));

        Assert.Same(failure, exception);
        Assert.Contains(
            loggerFactory.Entries,
            entry => entry.EventId.Id == (int)ProjectionStoreCode.StateWriteError && ReferenceEquals(entry.Exception, failure));
    }

    [Fact]
    public async Task SaveAsync_Batch_WritesExpandedParameterizedCommand()
    {
        using var context = new ProjectionStoreTestContext();
        var firstId = ProjectionStoreTestContext.CreateId("first");
        var secondId = ProjectionStoreTestContext.CreateId("second", ProjectionStoreTestContext.OtherProjectorId);
        var firstTimestamp = new DateTimeOffset(2026, 1, 1, 1, 2, 3, TimeSpan.Zero);
        var secondTimestamp = new DateTimeOffset(2026, 2, 3, 4, 5, 6, TimeSpan.FromHours(2));
        var first = ProjectionStoreTestContext.CreateProjection(
            firstId,
            1,
            new TestProjectionPayload("p1", 1),
            firstTimestamp);
        var second = ProjectionStoreTestContext.CreateProjection(
            secondId,
            2,
            new TestProjectionPayload("p2", 2),
            secondTimestamp);
        var token = Token;

        await context.Store.SaveAsync([first, second], token);

        var command = context.LastCommand;
        Assert.Equal(
            "SELECT batch ARRAY[@ih0,@ih1] ARRAY[@in0,@in1] ARRAY[@th0,@th1] ARRAY[@tn0,@tn1] ARRAY[@p0,@p1] ARRAY[@t0,@t1] ARRAY[@pl0,@pl1]",
            command.CommandText);
        Assert.Equal(token, Assert.Single(command.NonQueryTokens));
        Assert.Equal(
            [first.Payload, second.Payload],
            context.Serializer.SerializedInputs.Cast<TestProjectionPayload>().ToArray());

        var parameters = GetParameters(command);
        Assert.Equal(14, parameters.Count);
        Assert.Equal((long)firstId.Key.Hash, Assert.IsType<long>(parameters["@ih0"]));
        Assert.Equal("first", Assert.IsType<string>(parameters["@in0"]));
        Assert.Equal((long)firstId.ProjectorId.Hash, Assert.IsType<long>(parameters["@th0"]));
        Assert.Equal(firstId.ProjectorId.Value, Assert.IsType<string>(parameters["@tn0"]));
        Assert.Equal(1L, Assert.IsType<long>(parameters["@p0"]));
        Assert.Equal(firstTimestamp, Assert.IsType<DateTimeOffset>(parameters["@t0"]));
        Assert.Equal(context.Serializer.SerializedBytes, Assert.IsType<byte[]>(parameters["@pl0"]));
        Assert.Equal((long)secondId.Key.Hash, Assert.IsType<long>(parameters["@ih1"]));
        Assert.Equal("second", Assert.IsType<string>(parameters["@in1"]));
        Assert.Equal((long)secondId.ProjectorId.Hash, Assert.IsType<long>(parameters["@th1"]));
        Assert.Equal(secondId.ProjectorId.Value, Assert.IsType<string>(parameters["@tn1"]));
        Assert.Equal(2L, Assert.IsType<long>(parameters["@p1"]));
        Assert.Equal(secondTimestamp.ToUniversalTime(), Assert.IsType<DateTimeOffset>(parameters["@t1"]));
        Assert.Equal(context.Serializer.SerializedBytes, Assert.IsType<byte[]>(parameters["@pl1"]));

        await context.Store.SaveAsync([first, second], token);

        Assert.Single(context.Commands, item => item.CommandText.Contains("Filin_query", StringComparison.Ordinal));
        Assert.Equal(command.CommandText, context.LastCommand.CommandText);
    }

    [Fact]
    public async Task SaveAsync_BatchEmpty_ExecutesEmptyArraysCommandWithoutParameters()
    {
        using var context = new ProjectionStoreTestContext();

        await context.Store.SaveAsync([], Token);

        var command = context.LastCommand;
        Assert.Equal(
            "SELECT batch ARRAY[] ARRAY[] ARRAY[] ARRAY[] ARRAY[] ARRAY[] ARRAY[]",
            command.CommandText);
        Assert.Empty(command.Parameters.Cast<DbParameter>());
        Assert.True(command.WasNonQueryExecuted);
    }

    [Fact]
    public async Task SaveAsync_BatchWhenWriteFails_LogsAndRethrows()
    {
        using var loggerFactory = new TestLoggerFactory();
        using var context = new ProjectionStoreTestContext(loggerFactory: loggerFactory);
        var failure = new InvalidOperationException("batch failed");
        context.NonQueryFailure = failure;
        var projection = ProjectionStoreTestContext.CreateProjection(
            ProjectionStoreTestContext.CreateId(),
            10,
            new TestProjectionPayload("failed", 1));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            context.Store.SaveAsync([projection], Token));

        Assert.Same(failure, exception);
        Assert.Contains(
            loggerFactory.Entries,
            entry => entry.EventId.Id == (int)ProjectionStoreCode.StateBatchWriteError && ReferenceEquals(entry.Exception, failure));
    }

    [Fact]
    public async Task ClearAsync_WritesExpectedCommandAndParameters()
    {
        using var context = new ProjectionStoreTestContext();
        var id = ProjectionStoreTestContext.CreateId("clear-key");
        var token = Token;

        await context.Store.ClearAsync(id, new EventPosition(99), token);

        var command = context.LastCommand;
        Assert.Equal(ProjectionStoreTestContext.ClearQuery, command.CommandText);
        Assert.Equal(token, Assert.Single(command.NonQueryTokens));

        var parameters = GetParameters(command);
        Assert.Equal(5, parameters.Count);
        Assert.Equal((long)id.Key.Hash, Assert.IsType<long>(parameters["@id_hash"]));
        Assert.Equal("clear-key", Assert.IsType<string>(parameters["@id_name"]));
        Assert.Equal((long)id.ProjectorId.Hash, Assert.IsType<long>(parameters["@type_hash"]));
        Assert.Equal(id.ProjectorId.Value, Assert.IsType<string>(parameters["@type_name"]));
        Assert.Equal(99L, Assert.IsType<long>(parameters["@position"]));
    }

    [Fact]
    public async Task ClearAsyncWhenWriteFails_LogsAndRethrows()
    {
        using var loggerFactory = new TestLoggerFactory();
        using var context = new ProjectionStoreTestContext(loggerFactory: loggerFactory);
        var failure = new InvalidOperationException("clear failed");
        context.NonQueryFailure = failure;
        var id = ProjectionStoreTestContext.CreateId();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            context.Store.ClearAsync(id, new EventPosition(1), Token));

        Assert.Same(failure, exception);
        Assert.Contains(
            loggerFactory.Entries,
            entry => entry.EventId.Id == (int)ProjectionStoreCode.StateClearingError && ReferenceEquals(entry.Exception, failure));
    }

    static Dictionary<string, object> GetParameters(TestDbCommand command) =>
        command.Parameters
            .Cast<TestDbParameter>()
            .ToDictionary(static parameter => parameter.ParameterName, static parameter => parameter.Value);
}
