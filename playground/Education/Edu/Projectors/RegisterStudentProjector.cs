using Edu.Exceptions;
using Edu.ReadModels;

using Filin;

using V1 = Edu.DomainEvents.V1;

namespace Edu.Projectors;

[Projector("RegisterStudent", InMemoryOnly = true)]
[QueryEventTypes("StudentRegistered")]
[QueryTagParameters("student")]
sealed partial class RegisterStudentProjector : IProjector<StudentState>
{
    public static StudentState Project(DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.StudentRegistered evt => new StudentState(evt.StudentId, evt.Name),
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };

    public static StudentState Project(DcbEventSequenced domainEvent, StudentState state) =>
        domainEvent.Event.Payload switch
        {
            V1.StudentRegistered evt => throw new InvalidStateException($"Error apply event {typeof(V1.StudentRegistered).FullName}" +
                $" with StudentId {evt.StudentId} to {typeof(StudentState)} because it's already initialized with StudentId: {state.Id}"),
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };
}
