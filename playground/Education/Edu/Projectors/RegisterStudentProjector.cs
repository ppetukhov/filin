using Edu.Exceptions;
using Edu.ReadModels;

using Filin;

using V1 = Edu.DomainEvents.V1;

namespace Edu.Projectors;

[ProjectorId("RegisterStudent")]
[QueryEventTypes("StudentRegistered")]
[QueryTagParameters("student")]
sealed partial class RegisterStudentProjector : IProjector<StudentState>
{
    public static StudentState Project(DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.StudentRegistered evt => new StudentState(evt.StudentId, evt.Name),
            var evt => throw UnexpectedEventTypeException(evt)
        };

    public static StudentState Project(StudentState state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.StudentRegistered evt => throw new InvalidStateException($"Error apply event {typeof(V1.StudentRegistered).FullName}" +
                $" with StudentId {evt.StudentId} to {typeof(StudentState)} because it's already initialized with StudentId: {state.Id}")
                .EnrichWithProjector(typeof(RegisterStudentProjector)),
            var evt => throw UnexpectedEventTypeException(evt)
        };

    static UnexpectedEventTypeException UnexpectedEventTypeException(object? evt) =>
        new UnexpectedEventTypeException(evt?.GetType())
            .EnrichWithProjector(typeof(RegisterStudentProjector));
}
