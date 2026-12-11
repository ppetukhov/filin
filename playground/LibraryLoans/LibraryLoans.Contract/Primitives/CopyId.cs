using System.Text.Json.Serialization;

using ValueObjects;

namespace LibraryLoans;

/// <summary>
/// Identifier of a book copy.
/// </summary>
/// <example>copy-152-4125575255</example>
[JsonConverter(typeof(ValueObjectJsonConverter))]
public readonly record struct CopyId : IValueObject<string, CopyId>
{
    /// <summary>
    /// Gets the underlying string value of the copy identifier.
    /// </summary>
    public string Value => field ?? throw new InvalidOperationException("CopyId is not initialized.");

    /// <summary>
    /// Obsolete default constructor to prevent uninitialized value usage.
    /// </summary>
    [Obsolete("Use constructor or Create instead.", error: true)]
    public CopyId() => throw new InvalidOperationException("Use constructor or Create.");

    /// <summary>
    /// Initializes a new instance of the <see cref="CopyId"/> struct with the specified string value.
    /// </summary>
    /// <param name="value">The raw string identifier for the physical book copy.</param>
    public CopyId(string value)
    {
        ArgumentException.ThrowIfNullOrEmpty(value);
        Value = value;
    }

    /// <inheritdoc />
    public override string ToString() => Value;

    /// <inheritdoc />
    public static CopyId Create(string value) => new(value);

    /// <summary>
    /// Attempts to parse a string into a valid <see cref="CopyId"/>.
    /// </summary>
    /// <param name="value">The string to parse.</param>
    /// <param name="result">When this method returns, contains the parsed <see cref="CopyId"/>.</param>
    /// <returns><c>true</c> if parsing succeeded; otherwise <c>false</c>.</returns>

    public static bool TryParse(string? value, out CopyId result)
    {
        if (string.IsNullOrEmpty(value)) { result = default; return false; }
        result = new CopyId(value);
        return true;
    }
}
