using System.Text.Json.Serialization;

using ValueObjects;

namespace ProductReviews;

/// <summary>
/// Identifier of a customer. A non-empty string.
/// </summary>
/// <example>c10</example>
[JsonConverter(typeof(ValueObjectJsonConverter))]
public readonly record struct CustomerId : IValueObject<string, CustomerId>
{
    /// <inheritdoc/>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the struct was created via <c>default</c> and never initialized.
    /// </exception>
    public string Value =>
        field ?? throw new InvalidOperationException(
            "CustomerId is not initialized. Use the constructor or Create.");

    /// <summary>
    /// Prevents accidental initialization via <c>new CustomerId()</c>.
    /// </summary>
    /// <exception cref="InvalidOperationException">Always thrown.</exception>
    [Obsolete("Use the constructor or Create instead.", error: true)]
    public CustomerId()
    {
        throw new InvalidOperationException(
            "CustomerId must be created via the constructor or Create.");
    }

    /// <summary>
    /// Creates a customer identifier, validating that it is not empty.
    /// </summary>
    /// <param name="value">A non-empty string.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="value"/> is <c>null</c>, empty or whitespace.
    /// </exception>
    public CustomerId(string value)
    {
        ArgumentException.ThrowIfNullOrEmpty(value);

        Value = value;
    }

    /// <inheritdoc/>
    public override string ToString() => Value;

    /// <inheritdoc/>
    public static CustomerId Create(string value) => new(value);

    /// <summary>
    /// Binds a <see cref="CustomerId"/> from a route/query/header value in Minimal API.
    /// Returns <c>false</c> for empty or null input, causing a 400 Bad Request.
    /// </summary>
    /// <param name="value">The raw string from the request.</param>
    /// <param name="result">The parsed <see cref="CustomerId"/>, or <c>default</c> on failure.</param>
    /// <returns><c>true</c> if parsing succeeded; otherwise <c>false</c>.</returns>
    public static bool TryParse(string? value, out CustomerId result)
    {
        if (string.IsNullOrEmpty(value))
        {
            result = default;
            return false;
        }

        result = new CustomerId(value);
        return true;
    }
}
