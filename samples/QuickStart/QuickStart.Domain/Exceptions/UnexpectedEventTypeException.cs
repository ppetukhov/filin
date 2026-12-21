using Filin;

namespace QuickStart;

public sealed class UnexpectedEventTypeException : ProjectorException
{
    public UnexpectedEventTypeException()
        : base("An unexpected event type was encountered.")
    {
    }

    public UnexpectedEventTypeException(Type? eventType)
        : base($"An unexpected event type was encountered: '{eventType?.FullName ?? eventType?.Name ?? "null"}'.")
    {
    }

    public UnexpectedEventTypeException(string? message)
        : base(message)
    {
    }

    public UnexpectedEventTypeException(string? message, Exception? innerException)
        : base(message, innerException)
    {
    }
}
