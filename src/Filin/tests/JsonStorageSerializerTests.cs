using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

using Filin.Configuration;
using Filin.Serialization;

using Microsoft.Extensions.Options;

namespace Filin.Tests;

public class JsonStorageSerializerTests
{
    [Fact]
    public void Options_Default_ShouldDisallowUnmappedMembers()
    {
        var options = new JsonStorageSerializerOptions();

        Assert.Equal(JsonUnmappedMemberHandling.Disallow, options.SerializerOptions.UnmappedMemberHandling);
    }

    [Fact]
    public void Options_EachInstance_ShouldHaveIndependentSerializerOptions()
    {
        var first = new JsonStorageSerializerOptions();
        var second = new JsonStorageSerializerOptions();

        Assert.NotSame(first.SerializerOptions, second.SerializerOptions);
    }

    [Fact]
    public void SerializeAndDeserialize_ShouldRoundTripUsingJsonPropertyName()
    {
        var serializer = CreateSerializer(new JsonStorageSerializerOptions());
        var value = new SerializerPayload("Привет", 42);

        var bytes = serializer.Serialize(value).ToArray();
        var json = Encoding.UTF8.GetString(bytes);

        Assert.Contains("\"display_name\":", json, StringComparison.Ordinal);
        Assert.Contains("\"count\":42", json, StringComparison.Ordinal);

        var restored = Assert.IsType<SerializerPayload>(serializer.Deserialize(typeof(SerializerPayload), bytes));

        Assert.Equal(value, restored);
    }

    [Fact]
    public void Serialize_ShouldUseRuntimeType()
    {
        var serializer = CreateSerializer(new JsonStorageSerializerOptions());
        object value = new DerivedSerializerPayload("derived", 7);

        var bytes = serializer.Serialize(value);
        var json = Encoding.UTF8.GetString(bytes);

        Assert.Contains("\"base_name\":\"derived\"", json, StringComparison.Ordinal);
        Assert.Contains("\"extra\":7", json, StringComparison.Ordinal);
    }

    [Fact]
    public void Serialize_ShouldRespectConfiguredSerializerOptions()
    {
        var options = new JsonStorageSerializerOptions();
        options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        var serializer = CreateSerializer(options);

        var bytes = serializer.Serialize(new PlainPayload("value"));
        var json = Encoding.UTF8.GetString(bytes);

        Assert.Contains("\"name\":\"value\"", json, StringComparison.Ordinal);
    }

    [Fact]
    public void Deserialize_WhenJsonIsNull_ShouldThrowInvalidDataException()
    {
        var serializer = CreateSerializer(new JsonStorageSerializerOptions());

        var exception = Assert.Throws<InvalidDataException>(() =>
            serializer.Deserialize(typeof(SerializerPayload), Encoding.UTF8.GetBytes("null")));

        Assert.Contains(typeof(SerializerPayload).FullName!, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Deserialize_WhenUnmappedMemberPresent_ShouldThrowJsonException()
    {
        var serializer = CreateSerializer(new JsonStorageSerializerOptions());
        var json = """{"display_name":"name","count":1,"unknown":true}""";

        _ = Assert.Throws<JsonException>(() =>
            serializer.Deserialize(typeof(SerializerPayload), Encoding.UTF8.GetBytes(json)));
    }

    [Fact]
    public void Deserialize_WhenJsonIsMalformed_ShouldThrowJsonException()
    {
        var serializer = CreateSerializer(new JsonStorageSerializerOptions());

        _ = Assert.Throws<JsonException>(() =>
            serializer.Deserialize(typeof(SerializerPayload), Encoding.UTF8.GetBytes("{not-json")));
    }

    static JsonStorageSerializer CreateSerializer(JsonStorageSerializerOptions options) =>
        new(Options.Create(options));

    sealed record SerializerPayload([property: JsonPropertyName("display_name")] string Name, [property: JsonPropertyName("count")] int Count);

    record BaseSerializerPayload([property: JsonPropertyName("base_name")] string Name);

    sealed record DerivedSerializerPayload(string Name, [property: JsonPropertyName("extra")] int Extra) : BaseSerializerPayload(Name);

    sealed record PlainPayload(string Name);
}
