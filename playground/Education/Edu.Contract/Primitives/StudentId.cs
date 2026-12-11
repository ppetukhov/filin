using System.Text.Json.Serialization;

using ValueObjects;

namespace Edu;

/// <summary>
/// Identifier of a student.
/// </summary>
/// <example>94874fba-2c93-46e7-80fb-01a480cc77bb</example>
[JsonConverter(typeof(ValueObjectJsonConverter))]
public readonly record struct StudentId : IValueObject<Guid, StudentId>
{
    /// <inheritdoc/>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the struct was created via <c>default</c> and never initialized.
    /// </exception>
    public Guid Value => field != Guid.Empty
        ? field
        : throw new InvalidOperationException("StudentId is not initialized.");

    /// <summary>
    /// Prevents accidental initialization via default struct constructor.
    /// </summary>
    /// <exception cref="InvalidOperationException">Always thrown.</exception>
    [Obsolete("Use the constructor or Create instead.", error: true)]
    public StudentId() =>
        throw new InvalidOperationException(
            "StudentId must be created via the constructor or Create.");

    /// <summary>
    /// Creates a student identifier from a <see cref="Guid"/>, validating that it is not empty.
    /// </summary>
    /// <param name="value">A non-empty Guid.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="value"/> is <c>Guid.Empty</c>.
    /// </exception>
    public StudentId(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("StudentId cannot be empty.", nameof(value));
        }

        Value = value;
    }

    /// <inheritdoc/>
    public override string ToString() => Value.ToString("D");

    /// <inheritdoc/>
    public static StudentId Create(Guid value) => new(value);

    /// <summary>
    /// Creates a new random <see cref="StudentId"/>.
    /// </summary>
    public static StudentId New() => new(Guid.NewGuid());

    /// <summary>
    /// Binds a <see cref="StudentId"/> from a route/query/header value in Minimal API.
    /// </summary>
    /// <param name="value">The raw string from the request.</param>
    /// <param name="result">The parsed <see cref="StudentId"/>, or <c>default</c> on failure.</param>
    /// <returns><c>true</c> if parsing succeeded; otherwise <c>false</c>.</returns>
    public static bool TryParse(string? value, out StudentId result)
    {
        if (Guid.TryParse(value, out var guid) && guid != Guid.Empty)
        {
            result = new StudentId(guid);
            return true;
        }

        result = default;
        return false;
    }
}
