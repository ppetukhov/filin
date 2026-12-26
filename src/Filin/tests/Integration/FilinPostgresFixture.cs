using System.Diagnostics;
using System.Net;
using System.Net.Sockets;

using Npgsql;

namespace Filin.Tests.Integration;

public sealed class FilinPostgresFixture : IAsyncLifetime
{
    const string ApplicationName = "filin-core-integration";
    readonly string _projectName = $"filin-core-tests-{Environment.ProcessId}";
    string _composePath = null!;
    int _port;

    public NpgsqlDataSource AdminDataSource { get; private set; } = null!;

    public NpgsqlDataSource EventStoreDataSource { get; private set; } = null!;

    public NpgsqlDataSource ProjectionStoreDataSource { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        _composePath = FindComposeFile();
        _port = GetFreePort();

        try
        {
            await RunComposeAsync("up", "-d", "--build", "db");
            await WaitForSchemasAsync();
        }
        catch
        {
            await TryRunComposeAsync("down", "-v");
            throw;
        }

        AdminDataSource = NpgsqlDataSource.Create(CreateConnectionString("filin", "postgres", "postgres", searchPath: null));
        EventStoreDataSource = NpgsqlDataSource.Create(CreateConnectionString("filin", "svc_event_store_app", "svc_event_store_app", "event_store"));
        ProjectionStoreDataSource = NpgsqlDataSource.Create(CreateConnectionString("filin", "svc_projection_store_app", "svc_projection_store_app", "projection_store"));
    }

    public async ValueTask DisposeAsync()
    {
        if (ProjectionStoreDataSource is not null)
        {
            await ProjectionStoreDataSource.DisposeAsync();
        }

        if (EventStoreDataSource is not null)
        {
            await EventStoreDataSource.DisposeAsync();
        }

        if (AdminDataSource is not null)
        {
            await AdminDataSource.DisposeAsync();
        }

        await TryRunComposeAsync("down", "-v");
    }

    public async Task ResetAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await AdminDataSource.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            TRUNCATE TABLE event_store.dcb_events;
            UPDATE event_store.dcb_global_counter SET current_position = 0 WHERE counter_name = 'main_sequence';
            TRUNCATE TABLE projection_store.projections;
            """;
        _ = await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task WaitForListenerAsync(CancellationToken cancellationToken = default)
    {
        var deadline = DateTime.UtcNow.AddSeconds(15);

        while (DateTime.UtcNow < deadline)
        {
            await using var connection = await AdminDataSource.OpenConnectionAsync(cancellationToken);
            await using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT EXISTS (
                    SELECT 1
                    FROM pg_stat_activity
                    WHERE application_name = $1
                      AND query = 'LISTEN dcb_events'
                )
                """;
            _ = command.Parameters.AddWithValue(ApplicationName);

            if (await command.ExecuteScalarAsync(cancellationToken) is true)
            {
                return;
            }

            await Task.Delay(50, cancellationToken);
        }

        throw new TimeoutException("Event streaming service did not start listening for PostgreSQL notifications.");
    }

    string CreateConnectionString(string database, string username, string password, string? searchPath)
    {
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = "127.0.0.1",
            Port = _port,
            Database = database,
            Username = username,
            Password = password,
            ApplicationName = ApplicationName,
            IncludeErrorDetail = true,
            Timeout = 5
        };

        if (searchPath is not null)
        {
            builder.SearchPath = searchPath;
        }

        return builder.ConnectionString;
    }

    async Task WaitForSchemasAsync()
    {
        var deadline = DateTime.UtcNow.AddSeconds(90);

        while (DateTime.UtcNow < deadline)
        {
            try
            {
                if (await IsEventStoreSchemaReadyAsync() && await IsProjectionStoreSchemaReadyAsync())
                {
                    return;
                }
            }
            catch (Exception ex) when (ex is NpgsqlException or TimeoutException)
            {
            }

            await Task.Delay(250);
        }

        throw new TimeoutException("PostgreSQL schemas were not initialized in time.");
    }

    async Task<bool> IsEventStoreSchemaReadyAsync()
    {
        await using var connection = new NpgsqlConnection(CreateConnectionString("filin", "svc_event_store_app", "svc_event_store_app", "event_store"));
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT to_regclass('event_store.dcb_events_p1') IS NOT NULL
               AND to_regprocedure('event_store.dcb_read_events(bigint,event_store.dcb_query_item[])') IS NOT NULL
            """;

        return await command.ExecuteScalarAsync() is true;
    }

    async Task<bool> IsProjectionStoreSchemaReadyAsync()
    {
        await using var connection = new NpgsqlConnection(CreateConnectionString("filin", "svc_projection_store_app", "svc_projection_store_app", "projection_store"));
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT to_regclass('projection_store.projections') IS NOT NULL
               AND to_regprocedure('projection_store.upsert_projection(bigint,text,bigint,text,bigint,timestamp,bytea)') IS NOT NULL
               AND to_regprocedure('projection_store.upsert_projections_batch(bigint[],text[],bigint[],text[],bigint[],timestamp[],bytea[])') IS NOT NULL
               AND (
                   SELECT count(*)
                   FROM projection_store.filin_query
                   WHERE query_key IN ('ReadStorageKey', 'UpsertStorageKey', 'UpsertBatchStorageKey', 'ClearStorageKey')
               ) = 4
            """;

        return await command.ExecuteScalarAsync() is true;
    }

    async Task RunComposeAsync(params string[] arguments)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "docker",
            WorkingDirectory = Path.GetDirectoryName(_composePath),
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        startInfo.ArgumentList.Add("compose");
        startInfo.ArgumentList.Add("-p");
        startInfo.ArgumentList.Add(_projectName);
        startInfo.ArgumentList.Add("-f");
        startInfo.ArgumentList.Add(_composePath);

        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        startInfo.Environment["POSTGRES_PORT"] = _port.ToString(System.Globalization.CultureInfo.InvariantCulture);
        startInfo.Environment["POSTGRES_DB"] = "postgres";
        startInfo.Environment["POSTGRES_USER"] = "postgres";
        startInfo.Environment["POSTGRES_PASSWORD"] = "postgres";
        startInfo.Environment["PG_CRON_DB"] = "postgres";
        startInfo.Environment["PG_CRON_WORKER_PASSWORD"] = "cron_worker";
        startInfo.Environment["EVENT_STORE_DB"] = "filin";
        startInfo.Environment["EVENT_STORE_SCHEMA"] = "event_store";
        startInfo.Environment["EVENT_STORE_APP_USER"] = "svc_event_store_app";
        startInfo.Environment["EVENT_STORE_APP_PASSWORD"] = "svc_event_store_app";
        startInfo.Environment["PROJECTION_STORE_DB"] = "filin";
        startInfo.Environment["PROJECTION_STORE_SCHEMA"] = "projection_store";
        startInfo.Environment["PROJECTION_STORE_APP_USER"] = "svc_projection_store_app";
        startInfo.Environment["PROJECTION_STORE_APP_PASSWORD"] = "svc_projection_store_app";

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Failed to start 'docker' process.");

        var outputTask = process.StandardOutput.ReadToEndAsync();
        var errorTask = process.StandardError.ReadToEndAsync();

        using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        try
        {
            await process.WaitForExitAsync(cts.Token);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException($"'docker compose {string.Join(' ', arguments)}' timed out.");
        }

        var output = await outputTask;
        var error = await errorTask;

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"'docker compose {string.Join(' ', arguments)}' failed with exit code {process.ExitCode}.{Environment.NewLine}{output}{Environment.NewLine}{error}");
        }
    }

    async Task TryRunComposeAsync(params string[] arguments)
    {
        try
        {
            await RunComposeAsync(arguments);
        }
        catch
        {
        }
    }

    static int GetFreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    static string FindComposeFile()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);

        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "eng", "docker", "docker-compose.yml");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException("eng/docker/docker-compose.yml not found above AppContext.BaseDirectory.");
    }
}
