using System.Collections.Immutable;

namespace OptInToken;

public sealed record OptInRecord(
    bool IsPending,
    bool IsUsed,
    string Name,
    DateTimeOffset ExpiresAt);

public sealed record OptInState
{
    public ImmutableDictionary<(string EmailAddress, string Otp), OptInRecord> SignUps { get; init; } = [];
}
