using Filin.EventStore.Postgres.Internal;
using Filin.Storage;

using Npgsql;

namespace Filin.EventStore.Postgres.Tests.Internal;

sealed class AppendBlockTestDbCommandFactory(NpgsqlDataSource dataSource, IStorageSerializer serializer)
    : PgCommandFactory(dataSource, serializer)
{
    public AppendBlockTestDbCommand CommandToReturn { get; set; } = new();

    internal override NpgsqlCommand CreateAppendEventCommand(DcbEvent @event, AppendCondition appendCondition) => CommandToReturn;

    internal override NpgsqlCommand CreateAppendEventsCommand(IReadOnlyCollection<DcbEvent> events, AppendCondition appendCondition) => CommandToReturn;

    internal override NpgsqlCommand CreateReadEventsCommand(EventPosition afterPosition, DcbQuery query, int limit) => CommandToReturn;
}
