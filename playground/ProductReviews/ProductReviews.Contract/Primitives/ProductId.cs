using System.Text.Json.Serialization;

using ValueObjects;

namespace ProductReviews;

/// <summary>
/// Identifier of a product. A non-empty string.
/// </summary>
/// <example>p100</example>
[JsonConverter(typeof(ValueObjectJsonConverter))]
public readonly record struct ProductId : IValueObject<string, ProductId>
{
    /// <inheritdoc/>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the struct was created via <c>default</c> and never initialized.
    /// </exception>
    public string Value =>
        field ?? throw new InvalidOperationException(
            "ProductId is not initialized. Use the constructor or Create.");

    /// <summary>
    /// Creates a product identifier, validating that it is not empty.
    /// </summary>
    /// <param name="value">A non-empty string.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="value"/> is <c>null</c>, empty or whitespace.
    /// </exception>
    public ProductId(string value)
    {
        ArgumentException.ThrowIfNullOrEmpty(value);

        Value = value;
    }

    /// <summary>
    /// Prevents accidental initialization via <c>new ProductId()</c>.
    /// </summary>
    /// <exception cref="InvalidOperationException">Always thrown.</exception>
    [Obsolete("Use the constructor or Create instead.", error: true)]
    public ProductId()
    {
        throw new InvalidOperationException(
            "ProductId must be created via the constructor or Create.");
    }

    /// <inheritdoc/>
    public override string ToString() => Value;

    /// <inheritdoc/>
    public static ProductId Create(string value) => new(value);

    /// <summary>
    /// Binds a <see cref="ProductId"/> from a route/query/header value in Minimal API.
    /// Returns <c>false</c> for empty or null input, causing a 400 Bad Request.
    /// </summary>
    /// <param name="value">The raw string from the request.</param>
    /// <param name="result">The parsed <see cref="ProductId"/>, or <c>default</c> on failure.</param>
    /// <returns><c>true</c> if parsing succeeded; otherwise <c>false</c>.</returns>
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
