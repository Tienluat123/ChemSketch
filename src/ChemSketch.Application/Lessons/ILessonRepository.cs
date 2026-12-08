namespace ChemSketch.Application.Lessons;

public interface ILessonRepository
{
    Task<LessonPage> SearchAsync(string query, int page, int pageSize, CancellationToken cancellationToken);
    Task<LessonContent?> GetAsync(Guid id, CancellationToken cancellationToken);
    Task<LessonContent> CreateAsync(LessonDraft draft, CancellationToken cancellationToken);
    Task<LessonContent?> UpdateAsync(Guid id, LessonDraft draft, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(Guid id, long expectedVersion, CancellationToken cancellationToken);
}
