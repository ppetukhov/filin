using Edu.ReadModels;

using Filin;

namespace Edu.UseCases;

/// <summary>
/// Represents a command to register a student account.
/// </summary>
/// <param name="StudentId">The unique identifier of the student.</param>
/// <param name="Name">Student name.</param>
public sealed partial record RegisterStudent([EventTag("student")] StudentId StudentId, string Name) : ICommand<StudentState>;
