using Filin.Storage;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Npgsql;

namespace Filin.Configuration;

/// <inheritdoc cref="IConfigureOptions{TOptions}"/>
sealed class EventStorePostgresOptionsProvider(IServiceProvider sp, IOptions<TypeManifestOptions> typeManifestOptions) : IPostConfigureOptions<EventStorePostgresOptions>
{
    /// <inheritdoc/>
    public void PostConfigure(string? name, EventStorePostgresOptions options)
    {
        foreach (var kv in typeManifestOptions.Value.EventTypes)
        {
            options.EventTypes[kv.Key] = kv.Value;
        }

        if (options.DataSource is null)
        {
            string? connectionString = null;

            if (!string.IsNullOrEmpty(options.ConnectionName))
            {
                connectionString = sp.GetRequiredService<IConfiguration>().GetConnectionString(options.ConnectionName);
            }
            else if (!string.IsNullOrEmpty(options.ConnectionString))
            {
                connectionString = options.ConnectionString;
            }

            if (!string.IsNullOrEmpty(connectionString))
            {
                options.DataSource = NpgsqlDataSource.Create(connectionString);
            }
        }

        options.StorageSerializer ??= string.IsNullOrEmpty(options.SerializerKey)
                ? sp.GetRequiredService<IStorageSerializer>()
                : sp.GetRequiredKeyedService<IStorageSerializer>(options.SerializerKey);
    }
}
