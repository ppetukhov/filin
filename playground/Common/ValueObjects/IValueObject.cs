namespace ValueObjects;

/// <summary>
/// Contract for a value object wrapping a primitive of type <typeparamref name="TValue"/>.
/// Implemented by <c>record struct</c> types and serialized to JSON as the primitive itself
/// (without wrapping in an object).
/// </summary>
/// <typeparam name="TValue">The primitive type wrapped by the value object.</typeparam>
/// <typeparam name="TSelf">The implementing type itself (CRTP — curiously recurring template pattern).</typeparam>
public interface IValueObject<TValue, TSelf>
    where TValue : notnull
    where TSelf : struct, IValueObject<TValue, TSelf>
{
    /// <summary>
    /// Gets the primitive value wrapped by the value object.
    /// </summary>
    TValue Value { get; }

    /// <summary>
    /// Creates a value object from a primitive value.
    /// Used by the converter during deserialization; validation belongs here.
    /// </summary>
    /// <param name="value">The primitive value.</param>
    /// <returns>The value object instance.</returns>
    static abstract TSelf Create(TValue value);
}
