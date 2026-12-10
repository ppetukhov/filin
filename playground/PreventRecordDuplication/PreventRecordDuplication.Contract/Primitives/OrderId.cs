using System.Text.Json.Serialization;

using ValueObjects;

namespace PreventRecordDuplication;

/// <summary>
/// Strongly-typed unique identifier for an order.
/// </summary>
/// <example>ord-98214</example>
[JsonConverter(typeof(ValueObjectJsonConverter))]
public readonly record struct OrderId : IValueObject<string, OrderId>
{
    /// <inheritdoc/>
    public string Value => field ?? throw new InvalidOperationException("OrderId is not initialized.");

    /// <summary>
    /// Obsolete default constructor to prevent uninitialized instance creation.
    /// </summary>
    [Obsolete("Use constructor or Create instead.", error: true)]
    public OrderId() => throw new InvalidOperationException("Use constructor or Create.");

    /// <summary>
    /// Initializes a new instance of the <see cref="OrderId"/> struct.
    /// </summary>
    /// <param name="value">The raw string order identifier.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="value"/> is null or empty.</exception>
    public OrderId(string value)
    {
        ArgumentException.ThrowIfNullOrEmpty(value);
        Value = value.Trim();
    }

    /// <inheritdoc/>
    public override string ToString() => Value;

    /// <inheritdoc/>
    public static OrderId Create(string value) => new(value);

    /// <summary>
    /// Tries to parse a string value into a valid <see cref="OrderId"/>.
    /// </summary>
    /// <param name="value">The string value to parse.</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="OrderId"/> if successful.</param>
    /// <returns><c>true</c> if parsing succeeded; otherwise, <c>false</c>.</returns>
    public static bool TryParse(string? value, out OrderId result)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            result = default;
            return false;
        }

        result = new OrderId(value);
        return true;
    }
}
