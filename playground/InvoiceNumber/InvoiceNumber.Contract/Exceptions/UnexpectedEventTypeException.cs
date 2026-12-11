using Filin;

namespace InvoiceNumber.Exceptions;

/// <summary>
/// Exception thrown by projectors when an unexpected domain event type is encountered (FailFast principle).
/// </summary>
public sealed class UnexpectedEventTypeException : ProjectorException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UnexpectedEventTypeException"/> class for the specified event type.
    /// </summary>
    /// <param name="eventType">The unexpected event type encountered by the projector.</param>
    public UnexpectedEventTypeException(Type? eventType)
        : base($"An unexpected event type was encountered by projector: '{eventType?.FullName ?? eventType?.Name ?? "null"}'.")
    {
        if (eventType is not null)
        {
            Data["EventType"] = eventType.FullName ?? eventType.Name;
        }
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="UnexpectedEventTypeException"/> class.
    /// </summary>
    public UnexpectedEventTypeException() : base("An unexpected event type was encountered.")
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="UnexpectedEventTypeException"/> class with a custom message.
    /// </summary>
    public UnexpectedEventTypeException(string? message) : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="UnexpectedEventTypeException"/> class with an inner exception.
    /// </summary>
    public UnexpectedEventTypeException(string? message, Exception? innerException) : base(message, innerException)
    {
    }
}
