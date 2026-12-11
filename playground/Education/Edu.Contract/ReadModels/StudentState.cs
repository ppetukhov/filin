namespace Edu.ReadModels;

/// <summary>
/// Represents the domain read-state containing student name.
/// </summary>
/// <param name="Id">The unique identifier of the student.</param>
/// <param name="Name">Student name.</param>
/// <example>
/// {
///   "id": "94874fba-2c93-46e7-80fb-01a480cc77bb",
///   "name": "Roy A. Wilson"
/// }
/// </example>
public sealed partial record StudentState(StudentId Id, string Name);
