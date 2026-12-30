using Filin;

namespace UniqueUsername;

public sealed partial record RegisterAccount(
    [EventTag("username")] string Username,
    DateTimeOffset Now) : ICommand<UsernameState>;

public sealed partial record CloseAccount(
    [EventTag("username")] string Username,
    DateTimeOffset Now) : ICommand<UsernameState>;

public sealed partial record ChangeUsername(
    [EventTag("username")] string Username,
    [EventTag("new-username")] string NewUsername,
    DateTimeOffset Now) : ICommand<UsernameChangeState>;
