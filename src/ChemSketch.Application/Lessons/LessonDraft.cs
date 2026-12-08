namespace ChemSketch.Application.Lessons;

public sealed record LessonDraft(string Title, string Description, string Topic, string DocumentJson,
    long? ExpectedVersion = null);
