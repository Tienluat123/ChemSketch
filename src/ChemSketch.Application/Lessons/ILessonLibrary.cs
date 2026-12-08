namespace ChemSketch.Application.Lessons;

public interface ILessonLibrary
{
    Task<LessonPage> SearchAsync(string query, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<LessonContent?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<LessonContent> CreateAsync(LessonDraft draft, CancellationToken cancellationToken = default);
    Task<LessonContent?> UpdateAsync(Guid id, LessonDraft draft, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(Guid id, long expectedVersion, CancellationToken cancellationToken = default);
}
