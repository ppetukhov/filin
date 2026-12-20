using Filin;

namespace UniqueUsername;

static partial class DomainEvents
{
    internal static partial class V1
    {
        [EventType("AccountRegistered")]
        public sealed record AccountRegistered(
            [EventTag("username")] Username Username);

        [EventType("AccountClosed")]
        public sealed record AccountClosed(
            [EventTag("username")] Username Username);

        [EventType("UsernameClaimed")]
        public sealed record UsernameClaimed(
            [EventTag("username")] Username Username);

        [EventType("UsernameReleased")]
        public sealed record UsernameReleased(
            [EventTag("username")] Username Username);
    }
}
