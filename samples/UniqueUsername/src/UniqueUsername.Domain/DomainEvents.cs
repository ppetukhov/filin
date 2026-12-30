using Filin;

namespace UniqueUsername;

public static partial class DomainEvents
{
    public static partial class V1
    {
        [EventType("AccountRegistered")]
        public sealed record AccountRegistered([EventTag("username")] string Username);

        [EventType("AccountClosed")]
        public sealed record AccountClosed(
            [EventTag("username")] string Username,
            DateTimeOffset ClosedAt);

        [EventType("UsernameChanged")]
        public sealed record UsernameChanged(
            [EventTag("username")] string OldUsername,
            [EventTag("username")] string NewUsername,
            DateTimeOffset ChangedAt);
    }
}
