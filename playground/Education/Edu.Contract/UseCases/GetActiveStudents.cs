using Edu.ReadModels;

using Filin;

namespace Edu.UseCases;

/// <summary>
/// Represents a query request to retrieve all students.
/// </summary>
public sealed partial record GetActiveStudents : IQuery<ActiveStudents>;
