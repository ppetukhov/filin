using System.Text.Json.Serialization;

using ValueObjects;

namespace BikeRental;

/// <summary>
/// Identifier of a member. A non-empty string wrapper.
/// </summary>
/// <example>member-42</example>
[JsonConverter(typeof(ValueObjectJsonConverter))]
public readonly record struct MemberId : IValueObject<string, MemberId>
{
    /// <inheritdoc/>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the struct was created via <c>default</c> and never initialized.
    /// </exception>
    public string Value => field ?? throw new InvalidOperationException("MemberId is not initialized.");

    /// <summary>
    /// Prevents accidental initialization via default struct constructor.
    /// </summary>
    /// <exception cref="InvalidOperationException">Always thrown.</exception>
    [Obsolete("Use the constructor or Create instead.", error: true)]
    public MemberId() =>
        throw new InvalidOperationException(
            "MemberId must be created via the constructor or Create.");

    /// <summary>
    /// Creates a member identifier, validating that it is not empty.
    /// </summary>
    /// <param name="value">A non-empty string.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="value"/> is <c>null</c> or empty.
    /// </exception>
    public MemberId(string value)
    {
        ArgumentException.ThrowIfNullOrEmpty(value);
        Value = value;
    }

    /// <inheritdoc/>
    public override string ToString() => Value;

    /// <inheritdoc/>
    public static MemberId Create(string value) => new(value);

    /// <summary>
    /// Binds a <see cref="MemberId"/> from a route/query/header value in Minimal API.
    /// </summary>
    /// <param name="value">The raw string from the request.</param>
    /// <param name="result">The parsed <see cref="MemberId"/>, or <c>default</c> on failure.</param>
    /// <returns><c>true</c> if parsing succeeded; otherwise <c>false</c>.</returns>
    public static bool TryParse(string? value, out MemberId result)
    {
        if (string.IsNullOrEmpty(value)) { result = default; return false; }
        result = new MemberId(value);
        return true;
    }
}
