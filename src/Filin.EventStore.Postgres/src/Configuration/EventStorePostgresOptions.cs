using System.ComponentModel.DataAnnotations;

using Filin.Storage;

using Npgsql;

namespace Filin.Configuration;

/// <summary>
/// Options for Postgres EventStore storage.
/// </summary>
public sealed class EventStorePostgresOptions : IValidatableObject
{
    /// <summary>
    /// Gets config section name.
    /// </summary>
    public const string SectionName = "Filin:EventStore";

    /// <summary>
    /// Connection name.
    /// </summary>
    public string? ConnectionName { get; set; }

    /// <summary>
    /// Connection string for Postgres EventStore storage.
    /// </summary>
    public string? ConnectionString { get; set; }

    /// <summary>
    /// The serializer identity.
    /// </summary>
    public string? SerializerKey { get; set; }

    /// <summary>
    /// Gets the maximum number of concurrent append requests.
    /// </summary>
    /// <remarks>Default is 2.</remarks>
    [Range(1, 20)]
    public int MaxConcurrentAppendRequests { get; set; } = 2;

    /// <summary>
    /// Reading batch size.
    /// </summary>
    /// <remarks>Default is 1000.</remarks>
    [Range(1, 10_000)]
    public int BatchSize { get; set; } = 1000;

    /// <summary>
    /// Subscription event buffer.
    /// </summary>
    /// <remarks>Default is 1000.</remarks>
    [Range(1, 10_000)]
    public int SubscriptionEventBuffer { get; set; } = 1000;

    /// <summary>
    /// Appending queue size.
    /// </summary>
    /// <remarks>-1 unlimited capacity. Default is 1000.</remarks>
    [Range(-1, int.MaxValue)]
    public int AppendBoundedCapacity { get; set; } = 1000;

    /// <summary>
    /// <inheritdoc cref="EventStorePostgresBackoff" path="/summary"/>
    /// </summary>
    [Required]
    public required EventStorePostgresBackoff Backoff { get; set; } = new EventStorePostgresBackoff();

    /// <summary>
    /// Gets event types.
    /// </summary>
    public Dictionary<EventType, Type> EventTypes { get; } = [];

    /// <inheritdoc/>
    [Required]
    public required IStorageSerializer StorageSerializer { get; set; }

    /// <summary>
    /// Gets Data source.
    /// </summary>
    [Required]
    public required NpgsqlDataSource DataSource { get; set; }

    /// <inheritdoc/>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrEmpty(ConnectionString) && string.IsNullOrEmpty(ConnectionName) && (DataSource is null))
        {
            yield return new ValidationResult($"{nameof(EventStorePostgresOptions)}: Required '{nameof(ConnectionString)}' or '{nameof(ConnectionName)}' or '{nameof(DataSource)}'");
        }
    }
}
