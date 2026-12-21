using Npgsql;

using NpgsqlTypes;

namespace Filin.EventStore.Postgres.Internal;

static class NpgsqlCommandExtensions
{
    extension(NpgsqlCommand command)
    {
        internal void AddParameter(int value) =>
            command.Parameters.Add(new NpgsqlParameter { NpgsqlDbType = NpgsqlDbType.Integer, Value = value });

        internal void AddParameter(long value) =>
            command.Parameters.Add(new NpgsqlParameter { NpgsqlDbType = NpgsqlDbType.Bigint, Value = value });

        internal void AddParameter(string value) =>
            command.Parameters.Add(new NpgsqlParameter { NpgsqlDbType = NpgsqlDbType.Text, Value = value });
    }
}
