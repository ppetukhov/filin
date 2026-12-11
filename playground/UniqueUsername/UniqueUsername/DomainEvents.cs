using Filin;

namespace UniqueUsername;

static partial class DomainEvents
{
    internal static partial class V1
    {
        [EventType("AccountRegistered")]
        public sealed record AccountRegistered(
            [EventTag("account")] AccountId AccountId,
            [EventTag("username")] Username Username);

        [EventType("AccountClosed")]
        public sealed record AccountClosed(
            [EventTag("account")] AccountId AccountId);

        [EventType("UsernameClaimed")]
        public sealed record UsernameClaimed(
            [EventTag("account")] AccountId AccountId,
            [EventTag("username")] Username Username);

        [EventType("UsernameReleased")]
        public sealed record UsernameReleased(
            [EventTag("account")] AccountId AccountId,
            [EventTag("username")] Username Username);
    }
}
