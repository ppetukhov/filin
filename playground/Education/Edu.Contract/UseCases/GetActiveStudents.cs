using Edu.ReadModels;

using Filin;

namespace Edu.UseCases;

/// <summary>
/// Represents a query request to retrieve all students.
/// </summary>
public sealed record GetActiveStudents : IQuery<ActiveStudents>
{
    /// <inheritdoc/>
    public Tags GetTags() => [];
}
