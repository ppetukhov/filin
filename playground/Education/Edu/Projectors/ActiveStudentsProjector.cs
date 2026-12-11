using System.Collections.Immutable;

using Edu.Exceptions;
using Edu.ReadModels;

using Filin;

using V1 = Edu.DomainEvents.V1;

namespace Edu.Projectors;

/// <inheritdoc cref="IProjector{ActiveStudents}"/>
[ProjectorId("ActiveStudents")]
[QueryEventTypes("StudentRegistered")]
sealed partial class ActiveStudentsProjector : IProjector<ActiveStudents>
{
    /// <inheritdoc/>
    public static ActiveStudents Project(DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.StudentRegistered evt => Add(evt.StudentId, evt.Name),
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };

    /// <inheritdoc/>
    public static ActiveStudents Project(ActiveStudents state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.StudentRegistered evt => Upsert(state, evt.StudentId, evt.Name),
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };

    static ActiveStudents Add(StudentId studentId, string name) => new() { Students = ImmutableDictionary<StudentId, string>.Empty.Add(studentId, name) };

    static ActiveStudents Upsert(ActiveStudents state, StudentId studentId, string courseName) => state with { Students = state.Students.SetItem(studentId, courseName) };
}
