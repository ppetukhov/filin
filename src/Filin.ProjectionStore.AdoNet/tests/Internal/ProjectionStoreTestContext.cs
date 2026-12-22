using System.Data;
using System.Data.Common;

using Filin.Configuration;
using Filin.Storage;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Filin.ProjectionStore.AdoNet.Tests.Internal;

sealed record TestProjectionPayload(string Name, int Value);

sealed class ProjectionStoreTestContext : IDisposable
{
    public const string ReadStorageKey = "ReadStorageKey";
    public const string UpsertStorageKey = "UpsertStorageKey";
    public const string UpsertBatchStorageKey = "UpsertBatchStorageKey";
    public const string ClearStorageKey = "ClearStorageKey";

    public const string ReadQuery = "SELECT read @id_hash @id_name @type_hash @type_name";
    public const string UpsertQuery = "SELECT upsert @id_hash @id_name @type_hash @type_name @position @timestamp_utc @payload";
    public const string BatchQuery = "SELECT batch ARRAY[@id_hash] ARRAY[@id_name] ARRAY[@type_hash] ARRAY[@type_name] ARRAY[@position] ARRAY[@timestamp_utc] ARRAY[@payload]";
    public const string ClearQuery = "UPDATE clear @id_hash @id_name @type_hash @type_name @position";

    public static readonly ProjectorId DefaultProjectorId = new("TestProjector");
    public static readonly ProjectorId OtherProjectorId = new("OtherProjector");
    public static readonly DateTimeOffset DefaultTimestamp =
        new(2026, 1, 2, 3, 4, 5, TimeSpan.FromHours(3));

    public ProjectionStoreTestContext(
        Action<ProjectionStoreAdoNetOptions>? configure = null,
        ILoggerFactory? loggerFactory = null)
    {
        DataSource.ReaderHandler = HandleReaderAsync;
        DataSource.NonQueryHandler = HandleNonQueryAsync;

        var options = new ProjectionStoreAdoNetOptions
        {
            Invariant = "Npgsql",
            StorageSerializer = Serializer,
            DataSource = DataSource
        };
        options.ProjectionTypes[DefaultProjectorId] = typeof(TestProjectionPayload);

        configure?.Invoke(options);

        Store = new ProjectionStore(
            Options.Create(options),
            loggerFactory ?? NullLoggerFactory.Instance);
    }

    public TestDbDataSource DataSource { get; } = new();

    public TestStorageSerializer Serializer { get; } = new();

    public ProjectionStore Store { get; }

    public Func<DbDataReader> LoadReaderFactory { get; set; } = () => new TestDbDataReader(LoadColumns, []);

    public Exception? ReaderFailure { get; set; }

    public Exception? NonQueryFailure { get; set; }

    public IReadOnlyList<TestDbCommand> Commands => DataSource.Commands;

    public TestDbCommand LastCommand => Commands[^1];

    public static string[] LoadColumns => ["position", "timestamp_utc", "payload"];

    public static ProjectionId CreateId(string key = "key", ProjectorId? projectorId = null) =>
        new(projectorId ?? DefaultProjectorId, new IdSpan(key));

    public static ProjectionId CreateDefaultKeyId(ProjectorId? projectorId = null) =>
        new(projectorId ?? DefaultProjectorId, default);

    public static Projection CreateProjection(
        ProjectionId id,
        ulong position,
        object payload,
        DateTimeOffset? timestamp = null) => new()
        {
            Id = id,
            Position = new EventPosition(position),
            Timestamp = timestamp ?? DefaultTimestamp,
            Payload = payload
        };

    public void SetLoadResult(ulong position, DateTime timestampUtc, byte[] payload) =>
        LoadReaderFactory = () => new TestDbDataReader(
            LoadColumns,
            [[(long)position, timestampUtc, payload]]);

    public static TestDbDataReader CreateQueryReader() => new(
        ["query_key", "query_text"],
        [
            [ReadStorageKey, ReadQuery],
            [UpsertStorageKey, UpsertQuery],
            [UpsertBatchStorageKey, BatchQuery],
            [ClearStorageKey, ClearQuery]
        ]);

    public void Dispose() => DataSource.Dispose();

    Task<DbDataReader> HandleReaderAsync(
        TestDbCommand command,
        CommandBehavior behavior,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (command.CommandText.Contains("Filin_query", StringComparison.Ordinal))
        {
            return Task.FromResult<DbDataReader>(CreateQueryReader());
        }

        return ReaderFailure is not null
            ? Task.FromException<DbDataReader>(ReaderFailure)
            : Task.FromResult(LoadReaderFactory());
    }

    Task<int> HandleNonQueryAsync(TestDbCommand command, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return NonQueryFailure is not null
            ? Task.FromException<int>(NonQueryFailure)
            : Task.FromResult(1);
    }
}
