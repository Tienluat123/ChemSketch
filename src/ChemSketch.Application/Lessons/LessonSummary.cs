namespace ChemSketch.Application.Lessons;

public sealed record LessonSummary(Guid Id, string Title, string Description, string Topic,
    DateTimeOffset UpdatedAt, long Version);
