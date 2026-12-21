#nullable disable
using System.Collections;
using System.Data.Common;

using Filin.EventStore.Postgres.Internal;

namespace Filin.EventStore.Postgres.Tests.Internal;

sealed class TestEventDbDataReader : DbDataReader
{
    int _currentIndex = -1;

    public long Position { get; init; } = 1;
    public DateTime CreatedAt { get; init; } = new(2026, 12, 21, 10, 11, 12, DateTimeKind.Unspecified);
    public int EventTypeHash { get; init; }
    public string EventType { get; init; } = string.Empty;
    public long[] TagHashes { get; init; } = [];
    public string[] Tags { get; init; } = [];
    public byte[] Payload { get; init; } = "{}"u8.ToArray();

    public override bool Read()
    {
        _currentIndex++;
        return _currentIndex == 0;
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
        _ => throw new ArgumentOutOfRangeException(nameof(name))
    };

    public override long GetInt64(int ordinal) => ordinal == 0 ? Position : 0;
    public override int GetInt32(int ordinal) => ordinal == 2 ? EventTypeHash : 0;
    public override DateTime GetDateTime(int ordinal) => ordinal == 1 ? CreatedAt : default;
    public override string GetString(int ordinal) => ordinal == 3 ? EventType : string.Empty;

    public override T GetFieldValue<T>(int ordinal)
    {
        var value = ordinal switch
        {
            4 => TagHashes,
            5 => Tags,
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

        if (buffer is null)
        {
            return Payload.Length;
        }

        if (dataOffset >= Payload.Length)
        {
            return 0;
        }

        var count = (int)Math.Min(length, Payload.Length - dataOffset);
        Array.Copy(Payload, (int)dataOffset, buffer, bufferOffset, count);
        return count;
    }

    public override bool NextResult() => false;
    public override int FieldCount => 7;
    public override bool HasRows => true;
    public override bool IsClosed => false;
    public override int Depth => 0;
    public override int RecordsAffected => 1;

    public override object GetValue(int ordinal) => ordinal switch
    {
        0 => Position,
        1 => CreatedAt,
        2 => EventTypeHash,
        3 => EventType,
        4 => TagHashes,
        5 => Tags,
        6 => Payload,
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
    public override bool IsDBNull(int ordinal) => false;
    public override IEnumerator GetEnumerator() => throw new NotImplementedException();
}

#nullable restore
