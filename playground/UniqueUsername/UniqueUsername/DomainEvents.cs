using Filin;

namespace UniqueUsername;

static partial class DomainEvents
{
    internal static partial class V1
    {
        [EventType("AccountRegistered")]
        public sealed record AccountRegistered(
            [EventTag("account")] Guid AccountId,
            [EventTag("username")] string Username);

        [EventType("AccountClosed")]
        public sealed record AccountClosed(
            [EventTag("account")] Guid AccountId);

        [EventType("UsernameClaimed")]
        public sealed record UsernameClaimed(
            [EventTag("account")] Guid AccountId,
            [EventTag("username")] string Username);

        [EventType("UsernameReleased")]
        public sealed record UsernameReleased(
            [EventTag("account")] Guid AccountId,
            [EventTag("username")] string Username);
    }
}
