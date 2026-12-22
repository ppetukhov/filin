using System.Data;
using System.Data.Common;

namespace Filin.ProjectionStore.AdoNet.Tests.Internal;

sealed class TestDbDataSource : DbDataSource
{
    readonly List<TestDbConnection> _connections = [];

    public Func<TestDbCommand, CommandBehavior, CancellationToken, Task<DbDataReader>>? ReaderHandler { get; set; }

    public Func<TestDbCommand, CancellationToken, Task<int>>? NonQueryHandler { get; set; }

    public IReadOnlyList<TestDbConnection> Connections => _connections;

    public IReadOnlyList<TestDbCommand> Commands => _connections.SelectMany(static connection => connection.Commands).ToArray();

    public IReadOnlyList<CancellationToken> OpenTokens =>
        _connections.SelectMany(static connection => connection.OpenTokens).ToArray();

    public override string ConnectionString => string.Empty;

    protected override DbConnection CreateDbConnection()
    {
        var connection = new TestDbConnection(this);
        _connections.Add(connection);
        return connection;
    }
}
