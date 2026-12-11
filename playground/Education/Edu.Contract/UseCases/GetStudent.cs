using Edu.ReadModels;

using Filin;

namespace Edu.UseCases;

/// <summary>
/// Represents a query request to retrieve a student account.
/// </summary>
/// <param name="StudentId">The unique identifier of the student.</param>
public sealed partial record GetStudent([EventTag("student")] StudentId StudentId) : IQuery<StudentState>;
