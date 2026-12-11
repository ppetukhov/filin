using System.Text.Json.Serialization;

using ValueObjects;

namespace LibraryLoans;

/// <summary>
/// Strongly-typed identifier of a library member.
/// </summary>
/// <example>member-42</example>
[JsonConverter(typeof(ValueObjectJsonConverter))]
public readonly record struct MemberId : IValueObject<string, MemberId>
{
    /// <summary>
    /// Gets the underlying string value of the member identifier.
    /// </summary>
    public string Value => field ?? throw new InvalidOperationException("MemberId is not initialized.");

    /// <summary>
    /// Obsolete default constructor to prevent uninitialized value usage.
    /// </summary>
    [Obsolete("Use constructor or Create instead.", error: true)]
    public MemberId() => throw new InvalidOperationException("Use constructor or Create.");

    /// <summary>
    /// Initializes a new instance of the <see cref="MemberId"/> struct.
    /// </summary>
    /// <param name="value">The raw string identifier for the member.</param>
    public MemberId(string value)
    {
        ArgumentException.ThrowIfNullOrEmpty(value);
        Value = value;
    }

    /// <inheritdoc />
    public override string ToString() => Value;

    /// <summary>
    /// Creates a new <see cref="MemberId"/> from the specified string value.
    /// </summary>
    /// <param name="value">The string value.</param>
    /// <returns>A new <see cref="MemberId"/> instance.</returns>
    public static MemberId Create(string value) => new(value);

    /// <summary>
    /// Attempts to parse a string into a valid <see cref="MemberId"/>.
    /// </summary>
    /// <param name="value">The string to parse.</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="MemberId"/>.</param>
    /// <returns><c>true</c> if parsing succeeded; otherwise <c>false</c>.</returns>
    public static bool TryParse(string? value, out MemberId result)
    {
        if (string.IsNullOrEmpty(value))
        {
            result = default;
            return false;
        }

        result = new MemberId(value);
        return true;
    }
}
