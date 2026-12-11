using System.Text.Json.Serialization;

using ValueObjects;

namespace OptInToken;

/// <summary>
/// Strongly-typed email address value object.
/// </summary>
/// <example>user@example.com</example>
[JsonConverter(typeof(ValueObjectJsonConverter))]
public readonly record struct EmailAddress : IValueObject<string, EmailAddress>
{
    /// <inheritdoc/>
    public string Value => field ?? throw new InvalidOperationException("EmailAddress is not initialized.");

    /// <summary>
    /// Obsolete default constructor to prevent uninitialized instance creation.
    /// </summary>
    [Obsolete("Use constructor or Create instead.", error: true)]
    public EmailAddress() => throw new InvalidOperationException("Use constructor or Create.");

    /// <summary>
    /// Initializes a new instance of the <see cref="EmailAddress"/> struct.
    /// </summary>
    /// <param name="value">The raw email address string.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="value"/> is empty or invalid.</exception>
    public EmailAddress(string value)
    {
        ArgumentException.ThrowIfNullOrEmpty(value);

        if (!value.Contains('@', StringComparison.Ordinal))
        {
            throw new ArgumentException("Email address must contain an '@' character.", nameof(value));
        }

        Value = value.ToLowerInvariant().Trim();
    }

    /// <inheritdoc/>
    public override string ToString() => Value;

    /// <inheritdoc/>
    public static EmailAddress Create(string value) => new(value);

    /// <summary>
    /// Tries to parse a string value into a valid <see cref="EmailAddress"/>.
    /// </summary>
    /// <param name="value">The string value to parse.</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="EmailAddress"/> if successful.</param>
    /// <returns><c>true</c> if parsing succeeded; otherwise, <c>false</c>.</returns>
    public static bool TryParse(string? value, out EmailAddress result)
    {
        if (string.IsNullOrWhiteSpace(value) || !value.Contains('@', StringComparison.Ordinal))
        {
            result = default;
            return false;
        }

        result = new EmailAddress(value);
        return true;
    }
}
