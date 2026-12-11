using Edu.ReadModels;
using Edu.UseCases;

using Filin;

using static Edu.DomainEvents;

namespace Edu.Deciders;

/// <inheritdoc cref="IDecider{RegisterStudent, RegisterStudentState}"/>
[Decider]
sealed class RegisterStudentDecider : IDecider<RegisterStudent, StudentState>
{
    /// <inheritdoc/>
    public static DecideResult Decide(RegisterStudent command) =>
        new V1.StudentRegistered(command.Name) { StudentId = command.StudentId }.ToDcbEvent(command);

    /// <inheritdoc/>
    public static DecideResult Decide(RegisterStudent command, StudentState state) =>
        DomainErrors.Student.AlreadyRegistered(command.StudentId);
}
