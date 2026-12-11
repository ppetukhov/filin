using System.Text.Json.Serialization;

using ValueObjects;

namespace BikeRental;

/// <summary>
/// Identifier of a bike. A non-empty string wrapper.
/// </summary>
/// <example>bike-101</example>
[JsonConverter(typeof(ValueObjectJsonConverter))]
public readonly record struct BikeId : IValueObject<string, BikeId>
{
    /// <inheritdoc/>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the struct was created via <c>default</c> and never initialized.
    /// </exception>
    public string Value => field ?? throw new InvalidOperationException("BikeId is not initialized.");

    /// <summary>
    /// Prevents accidental initialization via default struct constructor.
    /// </summary>
    /// <exception cref="InvalidOperationException">Always thrown.</exception>
    [Obsolete("Use the constructor or Create instead.", error: true)]
    public BikeId() =>
        throw new InvalidOperationException(
            "BikeId must be created via the constructor or Create.");

    /// <summary>
    /// Creates a bike identifier, validating that it is not empty.
    /// </summary>
    /// <param name="value">A non-empty string.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="value"/> is <c>null</c> or empty.
    /// </exception>
    public BikeId(string value)
    {
        ArgumentException.ThrowIfNullOrEmpty(value);
        Value = value;
    }

    /// <inheritdoc/>
    public override string ToString() => Value;

    /// <inheritdoc/>
    public static BikeId Create(string value) => new(value);

    /// <summary>
    /// Binds a <see cref="BikeId"/> from a route/query/header value in Minimal API.
    /// </summary>
    /// <param name="value">The raw string from the request.</param>
    /// <param name="result">The parsed <see cref="BikeId"/>, or <c>default</c> on failure.</param>
    /// <returns><c>true</c> if parsing succeeded; otherwise <c>false</c>.</returns>
    public static bool TryParse(string? value, out BikeId result)
    {
        if (string.IsNullOrEmpty(value)) { result = default; return false; }
        result = new BikeId(value);
        return true;
    }
}
