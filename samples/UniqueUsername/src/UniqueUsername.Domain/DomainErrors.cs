using Filin;

namespace UniqueUsername;

static class DomainErrors
{
    internal static class Username
    {
        internal static DecideResult AlreadyTaken(string username) =>
            ("USERNAME_ALREADY_TAKEN", $"Username '{username}' is already taken.");

        internal static DecideResult NotInUse(string username) =>
            ("USERNAME_NOT_IN_USE", $"Username '{username}' is not in use.");
    }
}
