using System.Text.Json.Serialization;

using ValueObjects;

namespace InvoiceNumber;

/// <summary>
/// Strongly-typed unique identifier for an individual invoice.
/// </summary>
/// <example>inv-2026-000123</example>
[JsonConverter(typeof(ValueObjectJsonConverter))]
public readonly record struct InvoiceId : IValueObject<string, InvoiceId>
{
    /// <inheritdoc/>
    public string Value => field ?? throw new InvalidOperationException("InvoiceId is not initialized.");

    /// <summary>
    /// Obsolete default constructor to prevent uninitialized usage.
    /// </summary>
    [Obsolete("Use constructor or Create instead.", error: true)]
    public InvoiceId() => throw new InvalidOperationException("Use constructor or Create.");

    /// <summary>
    /// Initializes a new instance of the <see cref="InvoiceId"/> struct.
    /// </summary>
    /// <param name="value">The raw string identifier for the invoice.</param>
    public InvoiceId(string value)
    {
        ArgumentException.ThrowIfNullOrEmpty(value);
        Value = value;
    }

    /// <inheritdoc/>
    public override string ToString() => Value;

    /// <inheritdoc/>
    public static InvoiceId Create(string value) => new(value);

    /// <summary>
    /// Attempts to parse a string into a valid <see cref="InvoiceId"/>.
    /// </summary>
    public static bool TryParse(string? value, out InvoiceId result)
    {
        if (string.IsNullOrEmpty(value))
        {
            result = default;
            return false;
        }

        result = new InvoiceId(value);
        return true;
    }
}
