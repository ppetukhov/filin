#nullable disable
using System.Data;
using System.Data.Common;

using Npgsql;

namespace Filin.EventStore.Postgres.Tests.Internal;

sealed class AppendBlockTestDbCommand : NpgsqlCommand
{
    public DbDataReader ReaderToReturn { get; set; }
    public Exception ExceptionToThrow { get; set; }
    public Queue<Exception> ExceptionsToThrow { get; } = new();

    protected override Task<DbDataReader> ExecuteDbDataReaderAsync(CommandBehavior behavior, CancellationToken cancellationToken)
    {
        if (ExceptionsToThrow.TryDequeue(out var queued))
        {
            throw queued;
        }

        return ExceptionToThrow != null
            ? throw ExceptionToThrow
            : Task.FromResult<DbDataReader>(ReaderToReturn ?? new AppendBlockTestDbDataReader());
    }

    protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior) => throw new NotImplementedException();
}

#nullable restore
