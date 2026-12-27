#nullable disable
using System.Collections;
using System.Data.Common;

using Filin.EventStore.Postgres.Internal;

namespace Filin.EventStore.Postgres.Tests.Internal;

sealed class TestCheckpointRow
{
    public long? Position { get; init; }
    public DateTime CreatedAt { get; init; } = new(2026, 12, 21, 10, 11, 12, DateTimeKind.Unspecified);
    public int EventTypeHash { get; init; }
    public string EventType { get; init; } = string.Empty;
    public long[] TagHashes { get; init; } = [];
    public string[] Tags { get; init; } = [];
    public byte[] Payload { get; init; } = "{}"u8.ToArray();
    public long Checkpoint { get; init; }
}

sealed class TestCheckpointDbDataReader : DbDataReader
{
    readonly IReadOnlyList<TestCheckpointRow> _rows;
    int _currentIndex = -1;

    public TestCheckpointDbDataReader(params TestCheckpointRow[] rows) => _rows = rows;

    TestCheckpointRow CurrentRow => _rows[_currentIndex];

    public override bool Read()
    {
        _currentIndex++;
        return _currentIndex < _rows.Count;
    }

    public override Task<bool> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(Read());

    public override string GetName(int ordinal) => ordinal switch
    {
        0 => ColumnNames.Position,
        1 => ColumnNames.CreatedAt,
        2 => ColumnNames.EventTypeHash,
        3 => ColumnNames.EventType,
        4 => ColumnNames.TagHashes,
        5 => ColumnNames.Tags,
        6 => ColumnNames.Payload,
        7 => ColumnNames.Checkpoint,
        _ => string.Empty
    };

    public override int GetOrdinal(string name) => name switch
    {
        ColumnNames.Position => 0,
        ColumnNames.CreatedAt => 1,
        ColumnNames.EventTypeHash => 2,
        ColumnNames.EventType => 3,
        ColumnNames.TagHashes => 4,
        ColumnNames.Tags => 5,
        ColumnNames.Payload => 6,
        ColumnNames.Checkpoint => 7,
        _ => throw new ArgumentOutOfRangeException(nameof(name))
    };

    public override bool IsDBNull(int ordinal) => ordinal switch
    {
        0 => CurrentRow.Position is null,
        1 => CurrentRow.Position is null,
        2 => CurrentRow.Position is null,
        3 => CurrentRow.Position is null,
        4 => CurrentRow.Position is null,
        5 => CurrentRow.Position is null,
        6 => CurrentRow.Position is null,
        7 => false,
        _ => throw new ArgumentOutOfRangeException(nameof(ordinal))
    };

    public override long GetInt64(int ordinal) => ordinal switch
    {
        0 => CurrentRow.Position ?? 0,
        7 => CurrentRow.Checkpoint,
        _ => 0
    };

    public override int GetInt32(int ordinal) => ordinal == 2 ? CurrentRow.EventTypeHash : 0;
    public override DateTime GetDateTime(int ordinal) => ordinal == 1 ? CurrentRow.CreatedAt : default;
    public override string GetString(int ordinal) => ordinal == 3 ? CurrentRow.EventType : string.Empty;

    public override T GetFieldValue<T>(int ordinal)
    {
        var value = ordinal switch
        {
            4 => CurrentRow.TagHashes,
            5 => CurrentRow.Tags,
            _ => GetValue(ordinal)
        };

        return (T)value;
    }

    public override long GetBytes(int ordinal, long dataOffset, byte[] buffer, int bufferOffset, int length)
    {
        if (ordinal != 6)
        {
            return 0;
        }

        var payload = CurrentRow.Payload;

        if (buffer is null)
        {
            return payload.Length;
        }

        if (dataOffset >= payload.Length)
        {
            return 0;
        }

        var count = (int)Math.Min(length, payload.Length - dataOffset);
        Array.Copy(payload, (int)dataOffset, buffer, bufferOffset, count);
        return count;
    }

    public override bool NextResult() => false;
    public override int FieldCount => 8;
    public override bool HasRows => _rows.Count > 0;
    public override bool IsClosed => false;
    public override int Depth => 0;
    public override int RecordsAffected => _rows.Count;

    public override object GetValue(int ordinal) => ordinal switch
    {
        0 => CurrentRow.Position,
        1 => CurrentRow.CreatedAt,
        2 => CurrentRow.EventTypeHash,
        3 => CurrentRow.EventType,
        4 => CurrentRow.TagHashes,
        5 => CurrentRow.Tags,
        6 => CurrentRow.Payload,
        7 => CurrentRow.Checkpoint,
        _ => throw new ArgumentOutOfRangeException(nameof(ordinal))
    };

    public override object this[int ordinal] => GetValue(ordinal);
    public override object this[string name] => GetValue(GetOrdinal(name));
    public override bool GetBoolean(int ordinal) => false;
    public override byte GetByte(int ordinal) => 0;
    public override char GetChar(int ordinal) => '\0';
    public override long GetChars(int ordinal, long dataOffset, char[] buffer, int bufferOffset, int length) => 0;
    public override string GetDataTypeName(int ordinal) => string.Empty;
    public override decimal GetDecimal(int ordinal) => 0;
    public override double GetDouble(int ordinal) => 0;
    public override Type GetFieldType(int ordinal) => typeof(object);
    public override float GetFloat(int ordinal) => 0;
    public override Guid GetGuid(int ordinal) => Guid.Empty;
    public override short GetInt16(int ordinal) => 0;
    public override int GetValues(object[] values) => 0;
    public override IEnumerator GetEnumerator() => throw new NotImplementedException();
}

#nullable restore
