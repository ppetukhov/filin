#nullable disable
using System.Data;
using System.Data.Common;

namespace Filin.ProjectionStore.AdoNet.Tests.Internal;

sealed class TestDbConnection(TestDbDataSource dataSource) : DbConnection
{
    readonly List<TestDbCommand> _commands = [];
    readonly List<CancellationToken> _openTokens = [];
    ConnectionState _state = ConnectionState.Closed;

    public TestDbDataSource OwnerDataSource => dataSource;

    public IReadOnlyList<TestDbCommand> Commands => _commands;

    public IReadOnlyList<CancellationToken> OpenTokens => _openTokens;

    public override string ConnectionString { get; set; } = string.Empty;

    public override string Database => string.Empty;

    public override string DataSource => string.Empty;

    public override string ServerVersion => string.Empty;

    public override ConnectionState State => _state;

    public override void ChangeDatabase(string databaseName)
    {
    }

    public override void Close() => _state = ConnectionState.Closed;

    public override void Open()
    {
        _state = ConnectionState.Open;
        _openTokens.Add(CancellationToken.None);
    }

    public override Task OpenAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _state = ConnectionState.Open;
        _openTokens.Add(cancellationToken);
        return Task.CompletedTask;
    }

    protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) =>
        throw new NotSupportedException();

    protected override DbCommand CreateDbCommand()
    {
        var command = new TestDbCommand(this);
        _commands.Add(command);
        return command;
    }
}
#nullable restore
