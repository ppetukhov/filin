using System.Buffers;
using System.Data.Common;
using System.Diagnostics;

using Filin.Configuration;
using Filin.EventStore.Postgres.Internal;
using Filin.Storage;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Npgsql;

namespace Filin.EventStore.Postgres;

sealed partial class EventStore
{
    /// <inheritdoc/>
    sealed class AsyncEnumerable(
            PgCommandFactory commandFactory,
            DcbQuery query,
            EventPosition afterPosition,
            IOptions<EventStorePostgresOptions> options,
            ILogger logger) : IAsyncEnumerable<DcbEventSequenced>
    {
        /// <inheritdoc/>
        public IAsyncEnumerator<DcbEventSequenced> GetAsyncEnumerator(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var opt = options.Value;

#pragma warning disable CA2000 // Dispose objects before losing scope
            var command = commandFactory.CreateReadEventsCommand(afterPosition, query, opt.BatchSize);
#pragma warning restore CA2000 // Dispose objects before losing scope

            return new AsyncEnumerator(command, InitialEnumeratorEvent(afterPosition), logger, opt, cancellationToken);
        }
    }

    /// <inheritdoc/>
    sealed class AsyncEnumerator(
            NpgsqlCommand command,
            DcbEventSequenced initialEvent,
            ILogger logger,
            EventStorePostgresOptions options,
            CancellationToken cancellationToken
        ) : IAsyncEnumerator<DcbEventSequenced>
    {
        bool _disposed;
        Ordinals? _ordinals;
        NpgsqlDataReader? _reader;
        long _readCount;

        /// <inheritdoc/>
        public DcbEventSequenced Current { get; private set; } = initialEvent;

        /// <inheritdoc/>
        public async ValueTask<bool> MoveNextAsync()
        {
            try
            {
                ObjectDisposedException.ThrowIf(_disposed, this);

                if (cancellationToken.IsCancellationRequested)
                {
                    if (logger.IsEnabled(LogLevel.Debug))
                    {
                        logger.ReadingEventsCancelled(_readCount);
                    }

                    return false;
                }

                var reader = await GetReaderAsync().ConfigureAwait(false);
                Ordinals ordinals;

                while (true)
                {
                    if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        if (_readCount > 0 && _readCount % options.BatchSize == 0)
                        {
                            await reader.DisposeAsync().ConfigureAwait(false);

                            _reader = null;

                            var afterParam = command.Parameters[0]; // First param // [COMMAND_PARAMETER_NAME_AFTER];

                            var afterPosition = (long)Current.Position.Value;

                            if (afterParam.Value is long pos && pos != afterPosition)
                            {
                                afterParam.Value = afterPosition;

                                reader = await GetReaderAsync().ConfigureAwait(false);

                                continue;
                            }
                        }

                        if (logger.IsEnabled(LogLevel.Debug))
                        {
                            logger.EventsReaded(_readCount);
                        }

                        await reader.DisposeAsync().ConfigureAwait(false);
                        _reader = null;

                        return false;
                    }

                    _ = Interlocked.Increment(ref _readCount);

                    ordinals = _ordinals ??= Ordinals.CreateOrdinals(reader);

                    break;
                }

                var current = EventRowMapper.ReadEvent(reader, ordinals, options, logger);
                Debug.Assert(current.Position > Current.Position);
                Current = current;
            }
            catch (OperationCanceledException)
            {
                if (logger.IsEnabled(LogLevel.Debug))
                {
                    logger.ReadingEventsCancelled(_readCount);
                }

                return false;
            }
            catch (Exception ex)
            {
                logger.ErrorReadingEvents(ex);

                throw EventStoreException(ex);
            }

            return true;
        }

        /// <inheritdoc/>
        public async ValueTask DisposeAsync()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            _disposed = true;
            GC.SuppressFinalize(this);

            var reader = _reader;

            if (reader is not null)
            {
                _reader = null;
                await DisposeQuietlyAsync(reader.DisposeAsync).ConfigureAwait(false);
            }

            await command.DisposeAsync().ConfigureAwait(false);
        }

        async ValueTask<NpgsqlDataReader> GetReaderAsync()
        {
            var reader = _reader;

            if (reader is null)
            {
                if (logger.IsEnabled(LogLevel.Debug))
                {
                    logger.ReadingEvents();
                }

                reader = _reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            }

            return reader;
        }
    }

    internal static async ValueTask DisposeQuietlyAsync(Func<ValueTask> disposeAsync)
    {
#pragma warning disable CA1031 // Do not catch general exception types
        try
        {
            await disposeAsync().ConfigureAwait(false);
        }
        catch
        {
        }
#pragma warning restore CA1031 // Do not catch general exception types
    }

    internal static class EventRowMapper
    {
        internal static async Task<ReadResult> ReadResultAsync(
            DbDataReader reader,
            EventStorePostgresOptions options,
            ILogger logger,
            CancellationToken cancellationToken)
        {
            var events = new List<DcbEventSequenced>();
            Ordinals? ordinals = null;
            var checkpointOrdinal = -1;
            var checkpoint = default(EventPosition);

            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                ordinals ??= Ordinals.CreateOrdinals(reader);
                checkpointOrdinal = checkpointOrdinal < 0 ? reader.GetOrdinal(ColumnNames.Checkpoint) : checkpointOrdinal;
                checkpoint = new EventPosition((ulong)reader.GetInt64(checkpointOrdinal));

                if (reader.IsDBNull(ordinals.Position))
                {
                    continue;
                }

                events.Add(ReadEvent(reader, ordinals, options, logger));
            }

            return new ReadResult(events, checkpoint);
        }

        internal static DcbEventSequenced ReadEvent(
            DbDataReader reader,
            Ordinals ordinals,
            EventStorePostgresOptions options,
            ILogger logger)
        {
            var position = new EventPosition((ulong)reader.GetInt64(ordinals.Position));
            var timestamp = new DateTime(reader.GetDateTime(ordinals.CreatedAt).Ticks, DateTimeKind.Utc);
            var eventType = GetEventType(ordinalHash: ordinals.EventTypeHash, ordinalValue: ordinals.EventType, reader: reader);
            var tags = GetTags(reader, ordinals);

            if (!options.EventTypes.TryGetValue(eventType, out var payloadType))
            {
                var ex = new EventStoreException("Unknown runtime type for EventType.");
                ex.Data[nameof(DcbEvent.EventType)] = eventType;

                logger.ErrorReadingEvents(exception: ex);

                throw ex;
            }

            if (!reader.TryGetPayload(ordinal: ordinals.Payload, payloadType: payloadType, serializer: options.StorageSerializer, payload: out var data))
            {
                var ex = new EventStoreException("Corrupted event. Event data is null.");
                ex.Data[nameof(DcbEvent.EventType)] = eventType;
                ex.Data[nameof(DcbEvent.Payload)] = null;
                ex.Data[nameof(DcbEventSequenced.Timestamp)] = timestamp;
                ex.Data[nameof(DcbEventSequenced.Position)] = position;

                logger.ErrorReadingEvents(exception: ex);

                throw ex;
            }

            var dcbEvent = new DcbEvent { EventType = eventType, Tags = tags, Payload = data };

            return new DcbEventSequenced(position, timestamp, dcbEvent);
        }

        static EventType GetEventType(int ordinalHash, int ordinalValue, DbDataReader reader)
        {
            var name = reader.GetString(ordinalValue);
            var hash = (uint)reader.GetInt32(ordinalHash);

#pragma warning disable CS0618 // Type or member is obsolete
            return EventType.UnsafeCreate(name, hash);
#pragma warning restore CS0618 // Type or member is obsolete
        }

        static Tags GetTags(DbDataReader reader, Ordinals ordinals)
        {
            var tgNames = reader.GetFieldValue<string[]>(ordinals.Tags);

            if (tgNames.Length == 0)
            {
                return default;
            }

            var tgHashes = reader.GetFieldValue<long[]>(ordinals.TagHashes);
            var count = Math.Min(tgNames.Length, tgHashes.Length);

            if (count == 0)
            {
                return default;
            }

            Tag[]? rented = null;

            try
            {
                rented = ArrayPool<Tag>.Shared.Rent(count);

                for (var i = 0; i < count; i++)
                {
#pragma warning disable CS0618 // Type or member is obsolete
                    rented[i] = (Tag)IdSpan.UnsafeCreate(tgNames[i], (ulong)tgHashes[i]);
#pragma warning restore CS0618 // Type or member is obsolete
                }

                return [.. rented.AsSpan(0, count)];
            }
            finally
            {
                if (rented is not null)
                {
                    ArrayPool<Tag>.Shared.Return(rented);
                }
            }
        }
    }

    internal sealed record Ordinals
    {
        internal int Position { get; init; }
        internal int CreatedAt { get; init; }
        internal int EventTypeHash { get; init; }
        internal int EventType { get; init; }
        internal int TagHashes { get; init; }
        internal int Tags { get; init; }
        internal int Payload { get; init; }

        internal static Ordinals CreateOrdinals(DbDataReader reader) => new()
        {
            Position = reader.GetOrdinal(ColumnNames.Position),
            CreatedAt = reader.GetOrdinal(ColumnNames.CreatedAt),
            EventTypeHash = reader.GetOrdinal(ColumnNames.EventTypeHash),
            EventType = reader.GetOrdinal(ColumnNames.EventType),
            TagHashes = reader.GetOrdinal(ColumnNames.TagHashes),
            Tags = reader.GetOrdinal(ColumnNames.Tags),
            Payload = reader.GetOrdinal(ColumnNames.Payload)
        };
    }
}
