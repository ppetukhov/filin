using System.Text.Json.Serialization;

using ValueObjects;

namespace DynamicProductPrice;

/// <summary>
/// Strongly-typed unique identifier for a customer order.
/// </summary>
/// <example>order-88192</example>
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
    /// Initializes a new instance of the <see cref="OrderId"/> struct with a non-empty string value.
    /// </summary>
    /// <param name="value">The raw string identifier for the order.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="value"/> is null or empty.</exception>
    public OrderId(string value)
    {
        ArgumentException.ThrowIfNullOrEmpty(value);
        Value = value;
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
        if (string.IsNullOrEmpty(value))
        {
            result = default;
            return false;
        }

        result = new OrderId(value);
        return true;
    }
}
