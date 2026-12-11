using System.Collections.Concurrent;
using System.Linq.Expressions;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ValueObjects;

/// <inheritdoc/>
public sealed class ValueObjectJsonConverter : JsonConverterFactory
{
    static readonly ConcurrentDictionary<Type, JsonConverter> Cache = new();

    /// <inheritdoc/>
    public override bool CanConvert(Type typeToConvert)
    {
        ArgumentNullException.ThrowIfNull(typeToConvert);

        if (!typeToConvert.IsValueType)
        {
            return false;
        }

        foreach (var iface in typeToConvert.GetInterfaces())
        {
            if (iface.IsGenericType &&
                iface.GetGenericTypeDefinition() == typeof(IValueObject<,>))
            {
                return true;
            }
        }
        return false;
    }

    /// <inheritdoc/>
    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options) =>
        Cache.GetOrAdd(typeToConvert, static t =>
            {
                foreach (var iface in t.GetInterfaces())
                {
                    if (iface.IsGenericType &&
                        iface.GetGenericTypeDefinition() == typeof(IValueObject<,>))
                    {
                        var tValue = iface.GetGenericArguments()[0];
                        var converterType = typeof(ValueObjectJsonConverter<,>).MakeGenericType(tValue, t);
                        return (JsonConverter)Activator.CreateInstance(converterType)!;
                    }
                }
                throw new JsonException($"Type {t} is not a primitive value object");
            });
}

sealed class ValueObjectJsonConverter<TValue, TSelf> : JsonConverter<TSelf>
    where TValue : notnull
    where TSelf : struct, IValueObject<TValue, TSelf>
{
    static readonly Func<TSelf, TValue> ValueGetter = BuildValueGetter();

    public override TSelf Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var value = JsonSerializer.Deserialize<TValue>(ref reader, options)
            ?? throw new JsonException($"Cannot deserialize null into {typeof(TSelf).Name}");

        return TSelf.Create(value);
    }

    public override void Write(Utf8JsonWriter writer, TSelf value, JsonSerializerOptions options) =>
        WritePrimitive(writer, ValueGetter(value), options);

    static void WritePrimitive(Utf8JsonWriter writer, TValue value, JsonSerializerOptions options)
    {
        switch (value)
        {
            case string s:
                writer.WriteStringValue(s);
                break;
            case bool b:
                writer.WriteBooleanValue(b);
                break;
            case int i:
                writer.WriteNumberValue(i);
                break;
            case long l:
                writer.WriteNumberValue(l);
                break;
            case short sh:
                writer.WriteNumberValue(sh);
                break;
            case byte by:
                writer.WriteNumberValue(by);
                break;
            case decimal dec:
                writer.WriteNumberValue(dec);
                break;
            case double d:
                writer.WriteNumberValue(d);
                break;
            case float f:
                writer.WriteNumberValue(f);
                break;
            case Guid g:
                writer.WriteStringValue(g);
                break;
            case DateTime dt:
                writer.WriteStringValue(dt);
                break;
            case DateTimeOffset dto:
                writer.WriteStringValue(dto);
                break;
            default:
                JsonSerializer.Serialize<TValue>(writer, value, options);
                break;
        }
    }

    /// <summary>
    /// Builds a delegate that reads the concrete <c>Value</c> property of
    /// <typeparamref name="TSelf"/> without interface dispatch, avoiding boxing.
    /// Compiled once per closed generic type.
    /// </summary>
    /// <returns>A delegate that returns <c>Value</c> for a given <typeparamref name="TSelf"/>.</returns>
    /// <exception cref="JsonException">
    /// Thrown when <typeparamref name="TSelf"/> has no public instance <c>Value</c> property.
    /// </exception>
    static Func<TSelf, TValue> BuildValueGetter()
    {
        var param = Expression.Parameter(typeof(TSelf), "v");
        var prop = typeof(TSelf).GetProperty(
            nameof(IValueObject<,>.Value),
            BindingFlags.Public | BindingFlags.Instance)
            ?? throw new JsonException(
                $"Type {typeof(TSelf).Name} has no public instance 'Value' property");

        if (prop.PropertyType != typeof(TValue))
        {
            throw new JsonException(
                $"Property 'Value' on {typeof(TSelf).Name} has type {prop.PropertyType.Name}, " +
                $"expected {typeof(TValue).Name}");
        }

        var body = Expression.Property(param, prop);
        return Expression.Lambda<Func<TSelf, TValue>>(body, param).Compile();
    }
}
