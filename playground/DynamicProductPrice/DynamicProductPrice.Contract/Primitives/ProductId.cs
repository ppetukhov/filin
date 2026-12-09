using System.Text.Json.Serialization;

using ValueObjects;

namespace DynamicProductPrice;

/// <summary>
/// Strongly-typed unique identifier for a product.
/// </summary>
/// <example>prod-101</example>
[JsonConverter(typeof(ValueObjectJsonConverter))]
public readonly record struct ProductId : IValueObject<string, ProductId>
{
    /// <inheritdoc/>
    public string Value => field ?? throw new InvalidOperationException("ProductId is not initialized.");

    /// <summary>
    /// Obsolete default constructor to prevent uninitialized instance creation.
    /// </summary>
    [Obsolete("Use constructor or Create instead.", error: true)]
    public ProductId() => throw new InvalidOperationException("Use constructor or Create.");

    /// <summary>
    /// Initializes a new instance of the <see cref="ProductId"/> struct with a non-empty string value.
    /// </summary>
    /// <param name="value">The raw string identifier for the product.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="value"/> is null or empty.</exception>
    public ProductId(string value)
    {
        ArgumentException.ThrowIfNullOrEmpty(value);
        Value = value;
    }

    /// <inheritdoc/>
    public override string ToString() => Value;

    /// <inheritdoc/>
    public static ProductId Create(string value) => new(value);

    /// <summary>
    /// Tries to parse a string value into a valid <see cref="ProductId"/>.
    /// </summary>
    /// <param name="value">The string value to parse.</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="ProductId"/> if successful.</param>
    /// <returns><c>true</c> if parsing succeeded; otherwise, <c>false</c>.</returns>
    public static bool TryParse(string? value, out ProductId result)
    {
        if (string.IsNullOrEmpty(value))
        {
            result = default;
            return false;
        }

        result = new ProductId(value);
        return true;
    }
}
