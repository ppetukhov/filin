#nullable disable
using System.Data;
using System.Data.Common;

namespace Filin.ProjectionStore.AdoNet.Tests.Internal;

sealed class TestDbCommand(TestDbConnection connection) : DbCommand
{
    readonly TestDbParameterCollection _parameters = [];
    readonly List<CommandBehavior> _readerBehaviors = [];
    readonly List<CancellationToken> _readerTokens = [];
    readonly List<CancellationToken> _nonQueryTokens = [];

    public bool WasNonQueryExecuted { get; private set; }

    public IReadOnlyList<CommandBehavior> ReaderBehaviors => _readerBehaviors;

    public IReadOnlyList<CancellationToken> ReaderTokens => _readerTokens;

    public IReadOnlyList<CancellationToken> NonQueryTokens => _nonQueryTokens;

    public override string CommandText { get; set; } = string.Empty;

    public override int CommandTimeout { get; set; }

    public override CommandType CommandType { get; set; } = CommandType.Text;

    public override bool DesignTimeVisible { get; set; }

    public override UpdateRowSource UpdatedRowSource { get; set; }

    protected override DbConnection DbConnection
    {
        get => connection;
        set => throw new NotSupportedException();
    }

    protected override DbParameterCollection DbParameterCollection => _parameters;

    protected override DbTransaction DbTransaction
    {
        get => null;
        set => throw new NotSupportedException();
    }

    public override void Cancel()
    {
    }

    public override int ExecuteNonQuery() => ExecuteNonQueryAsync(CancellationToken.None).GetAwaiter().GetResult();

    public override async Task<int> ExecuteNonQueryAsync(CancellationToken cancellationToken)
    {
        _nonQueryTokens.Add(cancellationToken);
        WasNonQueryExecuted = true;

        var handler = connection.OwnerDataSource.NonQueryHandler;

        return handler is null
            ? 1
            : await handler(this, cancellationToken).ConfigureAwait(false);
    }

    public override object ExecuteScalar() => ExecuteScalarAsync(CancellationToken.None).GetAwaiter().GetResult();

    public override async Task<object> ExecuteScalarAsync(CancellationToken cancellationToken)
    {
        await using var reader = await ExecuteDbDataReaderAsync(CommandBehavior.Default, cancellationToken).ConfigureAwait(false);

        return await reader.ReadAsync(cancellationToken).ConfigureAwait(false)
            ? reader.GetValue(0)
            : null;
    }

    public override void Prepare()
    {
    }

    protected override DbParameter CreateDbParameter() => new TestDbParameter();

    protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior) =>
        ExecuteDbDataReaderAsync(behavior, CancellationToken.None).GetAwaiter().GetResult();

    protected override async Task<DbDataReader> ExecuteDbDataReaderAsync(CommandBehavior behavior, CancellationToken cancellationToken)
    {
        _readerBehaviors.Add(behavior);
        _readerTokens.Add(cancellationToken);

        var handler = connection.OwnerDataSource.ReaderHandler;

        if (handler is null)
        {
            return new TestDbDataReader([], []);
        }

        return await handler(this, behavior, cancellationToken).ConfigureAwait(false);
    }
}
#nullable restore
