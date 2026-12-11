using System.Text.Json.Serialization;

using ValueObjects;

namespace Edu;

/// <summary>
/// Identifier of a course.
/// </summary>
/// <example>3fa85f64-5717-4562-b3fc-2c963f66afa6</example>
[JsonConverter(typeof(ValueObjectJsonConverter))]
public readonly record struct CourseId : IValueObject<Guid, CourseId>
{
    /// <inheritdoc/>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the struct was created via <c>default</c> and never initialized.
    /// </exception>
    public Guid Value => field != Guid.Empty
        ? field
        : throw new InvalidOperationException("CourseId is not initialized.");

    /// <summary>
    /// Prevents accidental initialization via default struct constructor.
    /// </summary>
    /// <exception cref="InvalidOperationException">Always thrown.</exception>
    [Obsolete("Use the constructor or Create instead.", error: true)]
    public CourseId() =>
        throw new InvalidOperationException(
            "CourseId must be created via the constructor or Create.");

    /// <summary>
    /// Creates a course identifier from a <see cref="Guid"/>, validating that it is not empty.
    /// </summary>
    /// <param name="value">A non-empty Guid.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="value"/> is <c>Guid.Empty</c>.
    /// </exception>
    public CourseId(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("CourseId cannot be empty.", nameof(value));
        }

        Value = value;
    }

    /// <inheritdoc/>
    public override string ToString() => Value.ToString("D");

    /// <inheritdoc/>
    public static CourseId Create(Guid value) => new(value);

    /// <summary>
    /// Creates a new random <see cref="CourseId"/>.
    /// </summary>
    public static CourseId New() => new(Guid.NewGuid());

    /// <summary>
    /// Binds a <see cref="CourseId"/> from a route/query/header value in Minimal API.
    /// </summary>
    /// <param name="value">The raw string from the request.</param>
    /// <param name="result">The parsed <see cref="CourseId"/>, or <c>default</c> on failure.</param>
    /// <returns><c>true</c> if parsing succeeded; otherwise <c>false</c>.</returns>
    public static bool TryParse(string? value, out CourseId result)
    {
        if (Guid.TryParse(value, out var guid) && guid != Guid.Empty)
        {
            result = new CourseId(guid);
            return true;
        }

        result = default;
        return false;
    }
}
