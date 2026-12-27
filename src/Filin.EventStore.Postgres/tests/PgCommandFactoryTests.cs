using System.Data.Common;

using Filin.EventStore.Postgres.Internal;
using Filin.EventStore.Postgres.Tests.Internal;
using Filin.Storage;

using Npgsql;

using Xunit;

namespace Filin.EventStore.Postgres.Tests;

public sealed class PgCommandFactoryTests : IDisposable
{
    readonly NpgsqlDataSource _dataSource;
    readonly TestStorageSerializer _serializer;
    readonly PgCommandFactory _factory;

    public PgCommandFactoryTests()
    {
        _dataSource = NpgsqlDataSource.Create("Host=localhost;Database=test");
        _serializer = new TestStorageSerializer();
        _factory = new PgCommandFactory(_dataSource, _serializer);
    }

    #region CreateAppendEventCommand Tests

    [Fact]
    public void CreateAppendEventCommand_FastPath_GeneratesCorrectCommandTextAndParameters()
    {
        // Arrange
        var eventType = new EventType("UserCreated");
        var tag = new Tag("tenant:1");
        var @event = new DcbEvent
        {
            EventType = eventType,
            Tags = new Tags(tag),
            Payload = new { UserId = 42 }
        };

        var condition = new AppendCondition(
            FailIfEventsMatch: default,
            After: new EventPosition(100)
        );

        const string expectedSql = "SELECT * from dcb_append_event($1,($2,$3,array[$4],array[$5],$6::json)::dcb_event,VARIADIC array[]::dcb_query_item[]);";

        // Act
        var command = _factory.CreateAppendEventCommand(@event, condition);

        // Assert: 1
        Assert.NotNull(command);
        Assert.Equal(expectedSql, command.CommandText);

        // Assert: 2
        var parameters = command.Parameters.Cast<DbParameter>().ToList();
        Assert.Equal(6, parameters.Count);
        Assert.Equal(100L, parameters[0].Value);
        Assert.Equal((int)eventType.Hash, parameters[1].Value);
        Assert.Equal("UserCreated", parameters[2].Value);
        Assert.Equal((long)tag.Hash, parameters[3].Value);
        Assert.Equal("tenant:1", parameters[4].Value);
        Assert.Equal("{}", parameters[5].Value);
        Assert.Equal(1, _serializer.SerializeCallCount);
    }

    [Fact]
    public void CreateAppendEventCommand_SlowPath_WhenCacheKeyExceeded_GeneratesDynamicSql()
    {
        // Arrange
        var eventType = new EventType("LargeEvent");
        var tags = CreateLargeTagsCollection(20);
        var @event = new DcbEvent
        {
            EventType = eventType,
            Tags = tags,
            Payload = new { Data = "test" }
        };

        var condition = new AppendCondition(
            FailIfEventsMatch: default,
            After: new EventPosition(50)
        );

        const string expectedSql = "SELECT * from dcb_append_event($1,($2,$3,array[$4,$5,$6,$7,$8,$9,$10,$11,$12,$13,$14,$15,$16,$17,$18,$19,$20,$21,$22,$23],array[$24,$25,$26,$27,$28,$29,$30,$31,$32,$33,$34,$35,$36,$37,$38,$39,$40,$41,$42,$43],$44::json)::dcb_event,VARIADIC array[]::dcb_query_item[]);";

        // Act
        var command = _factory.CreateAppendEventCommand(@event, condition);

        // Assert: 1
        Assert.NotNull(command);
        Assert.Equal(expectedSql, command.CommandText);

        // Assert: 2
        var parameters = command.Parameters.Cast<DbParameter>().ToList();
        Assert.Equal(44, parameters.Count);
        Assert.Equal(50L, parameters[0].Value);
        Assert.Equal(1, _serializer.SerializeCallCount);
    }

    #endregion

    [Fact]
    public void CreateAppendEventCommand_SlowPath_WithManyQueryItemsAndNoTags_GeneratesDynamicSql()
    {
        var @event = new DcbEvent
        {
            EventType = "SlowSingle",
            Payload = new { Id = 1 }
        };
        DcbQuery query =
        [
            new DcbQueryItem(new EventType("QType")),
            new DcbQueryItem(new Tag("q1")),
            new DcbQueryItem(new Tag("q2")),
            new DcbQueryItem(new Tag("q3")),
            new DcbQueryItem(new EventType("QType2")).And(new Tag("q4")),
            new DcbQueryItem(new Tag("q5")),
            new DcbQueryItem(new Tag("q6"))
        ];
        var condition = new AppendCondition(query, new EventPosition(12));

        var command = _factory.CreateAppendEventCommand(@event, condition);

        Assert.StartsWith(
            "SELECT * from dcb_append_event($1,($2,$3,array[]::bigint[],array[]::text[],$4::json)::dcb_event,VARIADIC array[",
            command.CommandText,
            StringComparison.Ordinal);
        Assert.Contains("(array[$", command.CommandText, StringComparison.Ordinal);
        Assert.Contains("array[]::integer[],array[]::text[]", command.CommandText, StringComparison.Ordinal);
        Assert.Contains("array[]::bigint[],array[]::text[]", command.CommandText, StringComparison.Ordinal);
        var parameters = command.Parameters.Cast<DbParameter>().ToList();
        Assert.Equal(20, parameters.Count);
        Assert.Equal(12L, parameters[0].Value);
        Assert.Equal("SlowSingle", parameters[2].Value);
        Assert.Equal("{}", parameters[3].Value);
    }

    #region CreateAppendEventsCommand Tests

    [Fact]
    public void CreateAppendEventsCommand_WhenSingleEvent_DelegatesToSingleEventCommand()
    {
        // Arrange
        var eventType = new EventType("OrderPlaced");
        var events = new List<DcbEvent>
        {
            new() {
                EventType = eventType,
                Tags = default,
                Payload = new { OrderId = 1 }
            }
        };

        var condition = new AppendCondition(default, new EventPosition(10));

        const string expectedSql = "SELECT * from dcb_append_event($1,($2,$3,array[]::bigint[],array[]::text[],$4::json)::dcb_event,VARIADIC array[]::dcb_query_item[]);";

        // Act
        var command = _factory.CreateAppendEventsCommand(events, condition);

        // Assert
        Assert.NotNull(command);
        Assert.Equal(expectedSql, command.CommandText);

        var parameters = command.Parameters.Cast<DbParameter>().ToList();
        Assert.Equal(4, parameters.Count);
        Assert.Equal(10L, parameters[0].Value);
        Assert.Equal((int)eventType.Hash, parameters[1].Value);
        Assert.Equal("OrderPlaced", parameters[2].Value);
        Assert.Equal("{}", parameters[3].Value);
    }

    [Fact]
    public void CreateAppendEventsCommand_MultipleEvents_FastPath_GeneratesBatchSql()
    {
        // Arrange
        var ev1Type = new EventType("Event1");
        var ev2Type = new EventType("Event2");
        var events = new List<DcbEvent>
        {
            new() { EventType = ev1Type, Payload = "p1" },
            new() { EventType = ev2Type, Payload = "p2" }
        };

        var condition = new AppendCondition(default, new EventPosition(0));

        const string expectedSql = "SELECT * from dcb_append_events($1,array[($2,$3,array[]::bigint[],array[]::text[],$4::json)::dcb_event,($5,$6,array[]::bigint[],array[]::text[],$7::json)::dcb_event]::dcb_event[],VARIADIC array[]::dcb_query_item[]);";

        // Act
        var command = _factory.CreateAppendEventsCommand(events, condition);

        // Assert
        Assert.NotNull(command);
        Assert.Equal(expectedSql, command.CommandText);

        var parameters = command.Parameters.Cast<DbParameter>().ToList();
        Assert.Equal(7, parameters.Count);

        // $1: position
        Assert.Equal(0L, parameters[0].Value);

        // DcbEvent 1
        Assert.Equal((int)ev1Type.Hash, parameters[1].Value);
        Assert.Equal("Event1", parameters[2].Value);
        Assert.Equal("{}", parameters[3].Value);

        // DcbEvent 2
        Assert.Equal((int)ev2Type.Hash, parameters[4].Value);
        Assert.Equal("Event2", parameters[5].Value);
        Assert.Equal("{}", parameters[6].Value);

        Assert.Equal(2, _serializer.SerializeCallCount);
    }

    #endregion

    #region CreateReadEventsCommand Tests

    [Fact]
    public void CreateReadEventsCommand_FastPath_GeneratesCorrectCommandTextAndParameters()
    {
        // Arrange
        var afterPosition = new EventPosition(500);
        var eventType = new EventType("ItemAdded");
        var query = new DcbQuery(new DcbQueryItem(eventType));
        var limit = 100;

        const string expectedSql = "SELECT * from dcb_read_events($1,VARIADIC array[(array[$2],array[$3],array[]::bigint[],array[]::text[])]::dcb_query_item[]) LIMIT $4;";

        // Act
        var command = _factory.CreateReadEventsCommand(afterPosition, query, limit);

        // Assert: 1
        Assert.NotNull(command);
        Assert.Equal(expectedSql, command.CommandText);

        // Assert: 2
        var parameters = command.Parameters.Cast<DbParameter>().ToList();
        Assert.Equal(4, parameters.Count);

        Assert.Equal(500L, parameters[0].Value);
        Assert.Equal((int)eventType.Hash, parameters[1].Value);
        Assert.Equal("ItemAdded", parameters[2].Value);
        Assert.Equal(100, parameters[3].Value);
    }

    [Fact]
    public void CreateReadEventsCommand_FastPath_WithTags_VerifiesAllParametersInOrder()
    {
        // Arrange
        var afterPosition = new EventPosition(12345);
        var eventType = new EventType("OrderPlaced");
        var tag = new Tag("tenant:sales");
        var tags = new Tags(tag);
        var query = new DcbQuery(new DcbQueryItem([eventType], tags));
        var limit = 25;

        const string expectedSql = "SELECT * from dcb_read_events($1,VARIADIC array[(array[$2],array[$3],array[$4],array[$5])]::dcb_query_item[]) LIMIT $6;";

        // Act
        var command = _factory.CreateReadEventsCommand(afterPosition, query, limit);

        // Assert: 1
        Assert.NotNull(command);
        Assert.Equal(expectedSql, command.CommandText);

        // Assert: 2
        var parameters = command.Parameters.Cast<DbParameter>().ToList();
        Assert.Equal(6, parameters.Count);

        Assert.Equal(12345L, parameters[0].Value);
        Assert.Equal((int)eventType.Hash, parameters[1].Value);
        Assert.Equal("OrderPlaced", parameters[2].Value);
        Assert.Equal((long)tag.Hash, parameters[3].Value);
        Assert.Equal("tenant:sales", parameters[4].Value);
        Assert.Equal(25, parameters[5].Value);
    }

    [Fact]
    public void CreateReadEventsCommand_EmptyQuery_VerifiesParametersAndLimitPlaceholder()
    {
        // Arrange
        var afterPosition = new EventPosition(0);
        var query = default(DcbQuery);
        var limit = 50;

        const string expectedSql = "SELECT * from dcb_read_events($1) LIMIT $2;";

        // Act
        var command = _factory.CreateReadEventsCommand(afterPosition, query, limit);

        // Assert: 1
        Assert.NotNull(command);
        Assert.Equal(expectedSql, command.CommandText);

        // Assert: 2
        var parameters = command.Parameters.Cast<DbParameter>().ToList();
        Assert.Equal(2, parameters.Count);

        Assert.Equal(0L, parameters[0].Value);
        Assert.Equal(50, parameters[1].Value);
    }

    #region CreateReadEventsWithCheckpointCommand Tests

    [Fact]
    public void CreateReadEventsWithCheckpointCommand_FastPath_GeneratesCorrectCommandTextAndParameters()
    {
        // Arrange
        var afterPosition = new EventPosition(500);
        var eventType = new EventType("ItemAdded");
        var query = new DcbQuery(new DcbQueryItem(eventType));

        const string expectedSql = "SELECT * from dcb_read_events_with_checkpoint($1,VARIADIC array[(array[$2],array[$3],array[]::bigint[],array[]::text[])]::dcb_query_item[]);";

        // Act
        var command = _factory.CreateReadEventsWithCheckpointCommand(afterPosition, query);

        // Assert: 1
        Assert.NotNull(command);
        Assert.Equal(expectedSql, command.CommandText);

        // Assert: 2
        var parameters = command.Parameters.Cast<DbParameter>().ToList();
        Assert.Equal(3, parameters.Count);

        Assert.Equal(500L, parameters[0].Value);
        Assert.Equal((int)eventType.Hash, parameters[1].Value);
        Assert.Equal("ItemAdded", parameters[2].Value);
    }

    [Fact]
    public void CreateReadEventsWithCheckpointCommand_FastPath_WithTags_VerifiesAllParametersInOrder()
    {
        // Arrange
        var afterPosition = new EventPosition(12345);
        var eventType = new EventType("OrderPlaced");
        var tag = new Tag("tenant:sales");
        var tags = new Tags(tag);
        var query = new DcbQuery(new DcbQueryItem([eventType], tags));

        const string expectedSql = "SELECT * from dcb_read_events_with_checkpoint($1,VARIADIC array[(array[$2],array[$3],array[$4],array[$5])]::dcb_query_item[]);";

        // Act
        var command = _factory.CreateReadEventsWithCheckpointCommand(afterPosition, query);

        // Assert: 1
        Assert.NotNull(command);
        Assert.Equal(expectedSql, command.CommandText);

        // Assert: 2
        var parameters = command.Parameters.Cast<DbParameter>().ToList();
        Assert.Equal(5, parameters.Count);

        Assert.Equal(12345L, parameters[0].Value);
        Assert.Equal((int)eventType.Hash, parameters[1].Value);
        Assert.Equal("OrderPlaced", parameters[2].Value);
        Assert.Equal((long)tag.Hash, parameters[3].Value);
        Assert.Equal("tenant:sales", parameters[4].Value);
    }

    [Fact]
    public void CreateReadEventsWithCheckpointCommand_EmptyQuery_VerifiesParametersAndOverload()
    {
        // Arrange
        var afterPosition = new EventPosition(7);
        var query = default(DcbQuery);

        const string expectedSql = "SELECT * from dcb_read_events_with_checkpoint($1);";

        // Act
        var command = _factory.CreateReadEventsWithCheckpointCommand(afterPosition, query);

        // Assert: 1
        Assert.NotNull(command);
        Assert.Equal(expectedSql, command.CommandText);

        // Assert: 2
        var parameters = command.Parameters.Cast<DbParameter>().ToList();
        var parameter = Assert.Single(parameters);

        Assert.Equal(7L, parameter.Value);
    }

    [Fact]
    public void CreateReadEventsWithCheckpointCommand_SlowPath_WithManyQueryItems_GeneratesDynamicSql()
    {
        DcbQuery query =
        [
            new DcbQueryItem(new EventType("Type0")),
            new DcbQueryItem(new Tag("q1")),
            new DcbQueryItem(new Tag("q2")),
            new DcbQueryItem(new Tag("q3")),
            new DcbQueryItem(new Tag("q4")),
            new DcbQueryItem(new Tag("q5")),
            new DcbQueryItem(new Tag("q6")),
            new DcbQueryItem(new Tag("q7"))
        ];

        var command = _factory.CreateReadEventsWithCheckpointCommand(new EventPosition(9), query);

        Assert.StartsWith("SELECT * from dcb_read_events_with_checkpoint($1,VARIADIC array[", command.CommandText, StringComparison.Ordinal);
        Assert.Contains("array[]::bigint[],array[]::text[]", command.CommandText, StringComparison.Ordinal);
        Assert.Contains("(array[$", command.CommandText, StringComparison.Ordinal);
        Assert.Contains("(array[]::integer[],array[]::text[]", command.CommandText, StringComparison.Ordinal);
        Assert.EndsWith("]);", command.CommandText, StringComparison.Ordinal);
        Assert.DoesNotContain("LIMIT", command.CommandText, StringComparison.Ordinal);

        var parameters = command.Parameters.Cast<DbParameter>().ToList();
        Assert.Equal(17, parameters.Count);
        Assert.Equal(9L, parameters[0].Value);
        Assert.Contains(parameters, static p => Equals(p.Value, "Type0"));
        Assert.Contains(parameters, static p => Equals(p.Value, "q7"));
        Assert.Equal("Type0", parameters[^1].Value);
    }

    [Fact]
    public void CreateReadEventsWithCheckpointCommand_SlowPath_EmptyQuery_GeneratesOverloadCall()
    {
        var command = _factory.CreateReadEventsWithCheckpointCommand(new EventPosition(4), default);

        Assert.Equal("SELECT * from dcb_read_events_with_checkpoint($1);", command.CommandText);
        var parameters = command.Parameters.Cast<DbParameter>().ToList();
        var parameter = Assert.Single(parameters);
        Assert.Equal(4L, parameter.Value);
    }

    #endregion

    [Fact]
    public void CreateAppendEventsCommand_MultipleEvents_SlowPath_GeneratesDynamicSql()
    {
        var events = new List<DcbEvent>
        {
            new() { EventType = "Ev1", Tags = Tags.Create([new Tag("t1")]), Payload = "p1" },
            new() { EventType = "Ev2", Tags = Tags.Create([new Tag("t2")]), Payload = "p2" }
        };
        var queryItems = Enumerable.Range(0, 7)
            .Select(i => new DcbQueryItem(new Tag($"q{i}")))
            .ToArray();
        var condition = new AppendCondition(DcbQuery.Create(queryItems), new EventPosition(5));

        var command = _factory.CreateAppendEventsCommand(events, condition);

        Assert.StartsWith("SELECT * from dcb_append_events(", command.CommandText, StringComparison.Ordinal);
        Assert.Contains("array[(", command.CommandText, StringComparison.Ordinal);
        Assert.Contains("VARIADIC array[", command.CommandText, StringComparison.Ordinal);
        var parameters = command.Parameters.Cast<DbParameter>().ToList();
        Assert.Equal(1 + (5 * 2) + (7 * 2), parameters.Count);
        Assert.Equal(5L, parameters[0].Value);
        Assert.Equal(2, _serializer.SerializeCallCount);
    }

    [Fact]
    public void CreateReadEventsCommand_SlowPath_WithManyQueryItems_GeneratesDynamicSql()
    {
        DcbQuery query =
        [
            new DcbQueryItem(new EventType("Type0")),
            new DcbQueryItem(new Tag("q1")),
            new DcbQueryItem(new Tag("q2")),
            new DcbQueryItem(new Tag("q3")),
            new DcbQueryItem(new Tag("q4")),
            new DcbQueryItem(new Tag("q5")),
            new DcbQueryItem(new Tag("q6")),
            new DcbQueryItem(new Tag("q7"))
        ];

        var command = _factory.CreateReadEventsCommand(new EventPosition(9), query, 33);

        Assert.StartsWith("SELECT * from dcb_read_events($1,VARIADIC array[", command.CommandText, StringComparison.Ordinal);
        Assert.Contains("array[]::bigint[],array[]::text[]", command.CommandText, StringComparison.Ordinal);
        Assert.Contains("(array[$", command.CommandText, StringComparison.Ordinal);
        Assert.Contains("(array[]::integer[],array[]::text[]", command.CommandText, StringComparison.Ordinal);
        Assert.EndsWith(" LIMIT $18;", command.CommandText, StringComparison.Ordinal);
        var parameters = command.Parameters.Cast<DbParameter>().ToList();
        Assert.Equal(18, parameters.Count);
        Assert.Equal(9L, parameters[0].Value);
        Assert.Contains(parameters, static p => Equals(p.Value, "Type0"));
        Assert.Equal(33, parameters[^1].Value);
    }

    [Fact]
    public void CreateAppendEventsCommand_EmptyQuerySlowPath_WithNoTags_GeneratesEmptyVariadic()
    {
        var events = Enumerable.Range(0, 15)
            .Select(i => new DcbEvent
            {
                EventType = new EventType("SlowBatch"),
                Payload = new { Index = i }
            })
            .ToList();

        var command = _factory.CreateAppendEventsCommand(events, default);

        Assert.StartsWith("SELECT * from dcb_append_events(", command.CommandText, StringComparison.Ordinal);
        Assert.Contains("array[]::bigint[],array[]::text[]", command.CommandText, StringComparison.Ordinal);
        Assert.EndsWith(",VARIADIC array[]::dcb_query_item[]);", command.CommandText, StringComparison.Ordinal);
        var parameters = command.Parameters.Cast<DbParameter>().ToList();
        Assert.Equal(1 + (15 * 3), parameters.Count);
        Assert.Equal(0L, parameters[0].Value);
        Assert.Equal(15, _serializer.SerializeCallCount);
    }

    [Fact]
    public void CreateReadEventsCommand_WithWildcardQueryItems_GeneratesEmptyArrayTypes()
    {
        DcbQuery query =
        [
            new DcbQueryItem(new EventType("OrderPlaced")),
            new DcbQueryItem(new Tag("tenant:1")),
            new DcbQueryItem()
        ];

        var command = _factory.CreateReadEventsCommand(default, query, 10);

        Assert.Contains("array[]::integer[],array[]::text[]", command.CommandText, StringComparison.Ordinal);
        Assert.Contains("array[]::bigint[],array[]::text[]", command.CommandText, StringComparison.Ordinal);
        var parameters = command.Parameters.Cast<DbParameter>().ToList();
        Assert.Equal(6, parameters.Count);
        Assert.Equal(10, parameters[^1].Value);
    }

    [Fact]
    public void CreateAppendEventCommand_SetsExpectedNpgsqlParameterTypes()
    {
        var @event = new DcbEvent
        {
            EventType = "Event",
            Tags = Tags.Create([new Tag("tag")]),
            Payload = new { Id = 1 }
        };

        var command = _factory.CreateAppendEventCommand(@event, default);

        var parameters = command.Parameters.Cast<NpgsqlParameter>().ToList();
        Assert.Equal(NpgsqlTypes.NpgsqlDbType.Bigint, parameters[0].NpgsqlDbType);
        Assert.Equal(NpgsqlTypes.NpgsqlDbType.Integer, parameters[1].NpgsqlDbType);
        Assert.Equal(NpgsqlTypes.NpgsqlDbType.Text, parameters[2].NpgsqlDbType);
        Assert.Equal(NpgsqlTypes.NpgsqlDbType.Bigint, parameters[3].NpgsqlDbType);
        Assert.Equal(NpgsqlTypes.NpgsqlDbType.Text, parameters[4].NpgsqlDbType);
        Assert.Equal(NpgsqlTypes.NpgsqlDbType.Text, parameters[5].NpgsqlDbType);
    }

    #endregion

    #region Helpers

    static Tags CreateLargeTagsCollection(int count)
    {
        var tagList = new Tag[count];
        for (var i = 0; i < count; i++)
        {
            tagList[i] = new Tag($"tag_{i}");
        }
        return new Tags(tagList);
    }

    public void Dispose() => _dataSource.Dispose();

    #endregion
}
