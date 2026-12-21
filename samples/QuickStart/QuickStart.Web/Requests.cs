namespace QuickStart;

sealed record SubscribeRequest(Guid StudentId);

sealed record CreateCourseRequest(Guid CourseId, string Name);

sealed record RegisterStudentRequest(Guid StudentId, string Name);
