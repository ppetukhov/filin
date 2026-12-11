using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;

using ValueObjects;

namespace UniqueUsername;

/// <summary>
/// Strongly-typed unique identifier for an account.
/// </summary>
/// <example>018f673d-7677-435e-9bd0-8914fa2d805e</example>
[JsonConverter(typeof(ValueObjectJsonConverter))]
public readonly record struct AccountId : IValueObject<Guid, AccountId>, IParsable<AccountId>
{
    /// <inheritdoc/>
    public Guid Value { get; }

    /// <summary>
    /// Obsolete default constructor to prevent uninitialized instance creation.
    /// </summary>
    [Obsolete("Use constructor or Create instead.", error: true)]
    public AccountId() => throw new InvalidOperationException("Use constructor or Create.");

    /// <summary>
    /// Initializes a new instance of the <see cref="AccountId"/> struct.
    /// </summary>
    /// <param name="value">The raw Guid account identifier.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="value"/> is <see cref="Guid.Empty"/>.</exception>
    public AccountId(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("AccountId cannot be Guid.Empty.", nameof(value));
        }

        Value = value;
    }

    /// <inheritdoc/>
    public override string ToString() => Value.ToString("D");

    /// <inheritdoc/>
    public static AccountId Create(Guid value) => new(value);

    /// <summary>
    /// Generates a new <see cref="AccountId"/> with a random Guid.
    /// </summary>
    public static AccountId New() => new(Guid.NewGuid());

    /// <inheritdoc/>
    public static AccountId Parse(string s, IFormatProvider? provider = null)
    {
        ArgumentNullException.ThrowIfNull(s);
        return TryParse(s, provider, out var result)
            ? result
            : throw new FormatException($"String '{s}' was not in a valid format for {nameof(AccountId)}.");
    }

    /// <inheritdoc/>
    public static bool TryParse(
        [NotNullWhen(true)] string? s,
        IFormatProvider? provider,
        out AccountId result)
    {
        if (Guid.TryParse(s, provider, out var guid) && guid != Guid.Empty)
        {
            result = new AccountId(guid);
            return true;
        }

        result = default;
        return false;
    }

    /// <inheritdoc/>
    public static bool TryParse([NotNullWhen(true)] string? s, out AccountId result) =>
        TryParse(s, null, out result);
}
