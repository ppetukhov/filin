using System.Text;

using Filin.Storage;

namespace Filin.EventStore.Postgres.Tests.Internal;

sealed class TestStorageSerializer : IStorageSerializer
{
    public byte[] ResponseData { get; set; } = Encoding.UTF8.GetBytes("{}");
    public int SerializeCallCount { get; private set; }

    public Span<byte> Serialize(object input)
    {
        SerializeCallCount++;
        return ResponseData;
    }

    public object Deserialize(Type returnType, Span<byte> input) => new();
}
