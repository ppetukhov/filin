using System.Globalization;
using System.Text.Json.Serialization;

using ValueObjects;

namespace DynamicProductPrice;

/// <summary>
/// Strongly-typed monetary value object backed by a decimal amount.
/// </summary>
/// <example>19.99</example>
[JsonConverter(typeof(ValueObjectJsonConverter))]
public readonly record struct Money : IValueObject<decimal, Money>, IParsable<Money>
{
    /// <inheritdoc/>
    public decimal Value { get; }

    /// <summary>
    /// Obsolete default constructor to prevent uninitialized instance creation.
    /// </summary>
    [Obsolete("Use constructor or Create instead.", error: true)]
    public Money() => throw new InvalidOperationException("Use constructor or Create.");

    /// <summary>
    /// Initializes a new instance of the <see cref="Money"/> struct with the specified non-negative monetary amount.
    /// </summary>
    /// <param name="value">The monetary amount.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="value"/> is negative.</exception>
    public Money(decimal value)
    {
        if (value < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, "Money value cannot be negative.");
        }
        Value = value;
    }

    /// <inheritdoc/>
    public override string ToString() => Value.ToString("F2", CultureInfo.InvariantCulture);

    /// <inheritdoc/>
    public static Money Create(decimal value) => new(value);

    /// <inheritdoc/>
    public static bool TryParse(string? s, IFormatProvider? provider, out Money result)
    {
        if (decimal.TryParse(s, NumberStyles.Number, provider ?? CultureInfo.InvariantCulture, out var decimalValue) && decimalValue >= 0)
        {
            result = new Money(decimalValue);
            return true;
        }

        result = default;
        return false;
    }

    /// <inheritdoc/>
    public static bool TryParse(string? s, out Money result) => TryParse(s, CultureInfo.InvariantCulture, out result);

    /// <inheritdoc/>
    public static Money Parse(string s, IFormatProvider? provider) => throw new NotImplementedException();

    /// <summary>Creates a <see cref="Money"/> instance from a <see cref="decimal"/> value.</summary>
    public static Money FromDecimal(decimal value) => new(value);

    /// <summary>Extracts the underlying <see cref="decimal"/> value from a <see cref="Money"/> instance.</summary>
    public static decimal FromMoney(Money money) => money.Value;

    /// <summary>Implicit conversion operator from <see cref="Money"/> to <see cref="decimal"/>.</summary>
    public static implicit operator decimal(Money money) => money.Value;

    /// <summary>Explicit conversion operator from <see cref="decimal"/> to <see cref="Money"/>.</summary>
    public static explicit operator Money(decimal value) => new(value);

    /// <summary>Provides a named alternate method for adding two <see cref="Money"/> instances.</summary>
    public static Money Add(Money left, Money right) => left + right;

    /// <summary>Adds another <see cref="Money"/> amount to this instance.</summary>
    public Money Add(Money other) => this + other;

    /// <summary>Provides a named alternate method for multiplying <see cref="Money"/> by a quantity.</summary>
    public static Money Multiply(Money money, int quantity) => money * quantity;

    /// <summary>Provides a named alternate method for multiplying a quantity by <see cref="Money"/>.</summary>
    public static Money Multiply(int quantity, Money money) => quantity * money;

    /// <summary>Multiplies this <see cref="Money"/> instance by a quantity.</summary>
    public Money Multiply(int quantity) => this * quantity;

    /// <summary>Adds two <see cref="Money"/> values.</summary>
    public static Money operator +(Money left, Money right) => new(left.Value + right.Value);

    /// <summary>Multiplies <see cref="Money"/> by a quantity.</summary>
    public static Money operator *(Money money, int quantity) => new(money.Value * quantity);

    /// <summary>Multiplies a quantity by <see cref="Money"/>.</summary>
    public static Money operator *(int quantity, Money money) => new(money.Value * quantity);
}
