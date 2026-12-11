using System.Text.Json.Serialization;

using ValueObjects;

namespace InvoiceNumber;

/// <summary>
/// Strongly-typed identifier for an invoice sequence series (e.g., company or fiscal year series).
/// </summary>
/// <example>series-2026-US</example>
[JsonConverter(typeof(ValueObjectJsonConverter))]
public readonly record struct SeriesId : IValueObject<string, SeriesId>
{
    /// <inheritdoc/>
    public string Value => field ?? throw new InvalidOperationException("SeriesId is not initialized.");

    /// <summary>
    /// Obsolete default constructor to prevent uninitialized usage.
    /// </summary>
    [Obsolete("Use constructor or Create instead.", error: true)]
    public SeriesId() => throw new InvalidOperationException("Use constructor or Create.");

    /// <summary>
    /// Initializes a new instance of the <see cref="SeriesId"/> struct.
    /// </summary>
    /// <param name="value">The raw string series identifier.</param>
    public SeriesId(string value)
    {
        ArgumentException.ThrowIfNullOrEmpty(value);
        Value = value;
    }

    /// <inheritdoc/>
    public override string ToString() => Value;

    /// <inheritdoc/>
    public static SeriesId Create(string value) => new(value);

    /// <summary>
    /// Attempts to parse a string into a valid <see cref="SeriesId"/>.
    /// </summary>
    public static bool TryParse(string? value, out SeriesId result)
    {
        if (string.IsNullOrEmpty(value))
        {
            result = default;
            return false;
        }

        result = new SeriesId(value);
        return true;
    }
}
