using Edu.ReadModels;

using Filin;

namespace Edu.UseCases;

/// <summary>
/// Represents a query request to retrieve all active courses.
/// </summary>
public sealed partial record GetActiveCourses : IQuery<ActiveCourses>;
