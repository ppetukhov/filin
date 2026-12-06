using System.Text.Json.Serialization;

using ValueObjects;

namespace LibraryLoans;

/// <summary>
/// Represents a unique identifier for a book in the library.
/// </summary>
/// <example>book-978-0134494166</example>
[JsonConverter(typeof(ValueObjectJsonConverter))]
public readonly record struct BookId : IValueObject<string, BookId>
{
    /// <inheritdoc/>
    /// <exception cref="InvalidOperationException">Thrown when uninitialized.</exception>
    public string Value => field ?? throw new InvalidOperationException("BookId is not initialized.");

    /// <summary>
    /// Obsolete constructor to prevent default initialization.
    /// </summary>
    [Obsolete("Use constructor with value or Create instead.", error: true)]
    public BookId() => throw new InvalidOperationException("BookId must be created with a non-empty string value.");

    /// <summary>
    /// Initializes a new instance of the <see cref="BookId"/> struct with a non-empty string.
    /// </summary>
    /// <param name="value">The string value of the book identifier.</param>
    public BookId(string value)
    {
        ArgumentException.ThrowIfNullOrEmpty(value);
        Value = value;
    }

    /// <inheritdoc/>
    public override string ToString() => Value;

    /// <inheritdoc/>
    public static BookId Create(string value) => new(value);

    /// <summary>
    /// Tries to parse a string value into a <see cref="BookId"/>.
    /// </summary>
    public static bool TryParse(string? value, out BookId result)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            result = default;
            return false;
        }

        result = new BookId(value);
        return true;
    }
}
