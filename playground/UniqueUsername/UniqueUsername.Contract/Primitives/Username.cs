using System.Text.Json.Serialization;

using ValueObjects;

namespace UniqueUsername;

/// <summary>
/// Strongly-typed unique username value object. Automatically normalizes usernames to lowercase and trims whitespace.
/// </summary>
/// <example>johndoe</example>
[JsonConverter(typeof(ValueObjectJsonConverter))]
public readonly record struct Username : IValueObject<string, Username>
{
    /// <inheritdoc/>
    public string Value => field ?? throw new InvalidOperationException("Username is not initialized.");

    /// <summary>
    /// Obsolete default constructor to prevent uninitialized instance creation.
    /// </summary>
    [Obsolete("Use constructor or Create instead.", error: true)]
    public Username() => throw new InvalidOperationException("Use constructor or Create.");

    /// <summary>
    /// Initializes a new instance of the <see cref="Username"/> struct.
    /// </summary>
    /// <param name="value">The raw username string.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="value"/> is null, empty, or whitespace.</exception>
    public Username(string value)
    {
        ArgumentException.ThrowIfNullOrEmpty(value);
        var normalized = value.Trim().ToLowerInvariant();

        if (string.IsNullOrEmpty(normalized))
        {
            throw new ArgumentException("Username cannot be empty or whitespace.", nameof(value));
        }

        Value = normalized;
    }

    /// <inheritdoc/>
    public override string ToString() => Value;

    /// <inheritdoc/>
    public static Username Create(string value) => new(value);

    /// <summary>
    /// Tries to parse a string value into a valid normalized <see cref="Username"/>.
    /// </summary>
    /// <param name="value">The string value to parse.</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="Username"/> if successful.</param>
    /// <returns><c>true</c> if parsing succeeded; otherwise, <c>false</c>.</returns>
    public static bool TryParse(string? value, out Username result)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            result = default;
            return false;
        }

        result = new Username(value);
        return true;
    }
}
