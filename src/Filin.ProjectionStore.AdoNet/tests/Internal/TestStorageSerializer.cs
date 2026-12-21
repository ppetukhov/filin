using Filin.Storage;

namespace Filin.ProjectionStore.AdoNet.Tests.Internal;

sealed class TestStorageSerializer : IStorageSerializer
{
    readonly List<object> _serializedInputs = [];
    readonly List<(Type ReturnType, byte[] Data)> _deserializeCalls = [];

    public Func<object, byte[]>? SerializeHandler { get; set; }

    public Func<Type, byte[], object>? DeserializeHandler { get; set; }

    public byte[] SerializedBytes { get; set; } = [1, 2, 3];

    public IReadOnlyList<object> SerializedInputs => _serializedInputs;

    public IReadOnlyList<(Type ReturnType, byte[] Data)> DeserializeCalls => _deserializeCalls;

    public Span<byte> Serialize(object input)
    {
        _serializedInputs.Add(input);
        return SerializeHandler?.Invoke(input) ?? SerializedBytes;
    }

    public object Deserialize(Type returnType, Span<byte> input)
    {
        var data = input.ToArray();
        _deserializeCalls.Add((returnType, data));

        return DeserializeHandler?.Invoke(returnType, data)
            ?? throw new InvalidOperationException("No deserialize handler was configured.");
    }
}
