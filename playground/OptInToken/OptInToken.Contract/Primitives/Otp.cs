using System.Text.Json.Serialization;

using ValueObjects;

namespace OptInToken;

/// <summary>
/// Strongly-typed One-Time Password (OTP) value object.
/// </summary>
/// <example>"444444"</example>
[JsonConverter(typeof(ValueObjectJsonConverter))]
public readonly record struct Otp : IValueObject<string, Otp>
{
    /// <inheritdoc/>
    public string Value => field ?? throw new InvalidOperationException("Otp is not initialized.");

    /// <summary>
    /// Obsolete default constructor to prevent uninitialized instance creation.
    /// </summary>
    [Obsolete("Use constructor or Create instead.", error: true)]
    public Otp() => throw new InvalidOperationException("Use constructor or Create.");

    /// <summary>
    /// Initializes a new instance of the <see cref="Otp"/> struct.
    /// </summary>
    /// <param name="value">The raw OTP token string.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="value"/> is null or empty.</exception>
    public Otp(string value)
    {
        ArgumentException.ThrowIfNullOrEmpty(value);
        Value = value.Trim();
    }

    /// <inheritdoc/>
    public override string ToString() => Value;

    /// <inheritdoc/>
    public static Otp Create(string value) => new(value);

    /// <summary>
    /// Tries to parse a string value into a valid <see cref="Otp"/>.
    /// </summary>
    /// <param name="value">The string value to parse.</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Otp"/> if successful.</param>
    /// <returns><c>true</c> if parsing succeeded; otherwise, <c>false</c>.</returns>
    public static bool TryParse(string? value, out Otp result)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            result = default;
            return false;
        }

        result = new Otp(value);
        return true;
    }
}
