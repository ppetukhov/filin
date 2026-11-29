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
            var evt => throw UnexpectedEventTypeException(evt)
        };

    /// <inheritdoc/>
    public static ActiveStudents Project(ActiveStudents state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.StudentRegistered evt => Upsert(state, evt.StudentId, evt.Name),
            var data => throw UnexpectedEventTypeException(data)
        };

    static ActiveStudents Add(Guid studentId, string name) => new() { Students = ImmutableDictionary<Guid, string>.Empty.Add(studentId, name) };

    static ActiveStudents Upsert(ActiveStudents state, Guid studentId, string courseName) => state with { Students = state.Students.SetItem(studentId, courseName) };

    static UnexpectedEventTypeException UnexpectedEventTypeException(object? evt) =>
        new UnexpectedEventTypeException(evt?.GetType())
            .EnrichWithProjector(typeof(ActiveStudentsProjector));
}
