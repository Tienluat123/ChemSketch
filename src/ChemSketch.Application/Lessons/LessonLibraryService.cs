using System.Text;
using ChemSketch.Application.Persistence;

namespace ChemSketch.Application.Lessons;

public sealed class LessonLibraryService : ILessonLibrary
{
    public const int MaximumDocumentBytes = 2_000_000;
    private readonly ILessonRepository repository;
    private readonly IDocumentSerializer serializer;

    public LessonLibraryService(ILessonRepository repository, IDocumentSerializer serializer)
    {
        this.repository = repository;
        this.serializer = serializer;
    }

    public Task<LessonPage> SearchAsync(string query, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 50 || query.Length > 200)
            throw new ArgumentException("Trang phải từ 1, số bài mỗi trang từ 1–50 và từ khóa tối đa 200 ký tự.");
        return repository.SearchAsync(query.Trim(), page, pageSize, cancellationToken);
    }

    public Task<LessonContent?> GetAsync(Guid id, CancellationToken cancellationToken = default) => repository.GetAsync(id, cancellationToken);

    public Task<LessonContent> CreateAsync(LessonDraft draft, CancellationToken cancellationToken = default)
        => repository.CreateAsync(Validate(draft), cancellationToken);

    public Task<LessonContent?> UpdateAsync(Guid id, LessonDraft draft, CancellationToken cancellationToken = default)
    {
        if (draft.ExpectedVersion is null or < 1)
            throw new ArgumentException("Thiếu phiên bản bài giảng cần cập nhật.");
        return repository.UpdateAsync(id, Validate(draft), cancellationToken);
    }

    public Task<bool> DeleteAsync(Guid id, long expectedVersion, CancellationToken cancellationToken = default)
    {
        if (expectedVersion < 1)
            throw new ArgumentException("Thiếu phiên bản bài giảng cần xóa.");
        return repository.DeleteAsync(id, expectedVersion, cancellationToken);
    }

    private LessonDraft Validate(LessonDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);
        if (string.IsNullOrWhiteSpace(draft.Title) || draft.Title.Length > 120
            || draft.Description is null || draft.Description.Length > 2000
            || string.IsNullOrWhiteSpace(draft.Topic) || draft.Topic.Length > 80)
            throw new ArgumentException("Nhập tên bài (tối đa 120 ký tự), chủ đề (80) và mô tả (2000).");
        if (string.IsNullOrWhiteSpace(draft.DocumentJson)
            || Encoding.UTF8.GetByteCount(draft.DocumentJson) > MaximumDocumentBytes)
            throw new ArgumentException("Bản vẽ rỗng hoặc vượt giới hạn 2 MB.");

        // Dùng cùng bộ đọc file desktop: graph, metadata và phiên bản JSON được kiểm tra trước khi lưu.
        var document = serializer.Deserialize(draft.DocumentJson);
        if (document.Molecules.All(molecule => molecule.Atoms.Count == 0) && document.DiagramItems.Count == 0)
            throw new ArgumentException("Bài giảng cần có ít nhất một cấu trúc hoặc chú thích.");
        var normalizedJson = serializer.Serialize(document);
        if (Encoding.UTF8.GetByteCount(normalizedJson) > MaximumDocumentBytes)
            throw new ArgumentException("Bản vẽ sau chuẩn hóa vượt giới hạn 2 MB.");
        return draft with { Title = draft.Title.Trim(), Description = draft.Description.Trim(),
            Topic = draft.Topic.Trim(), DocumentJson = normalizedJson };
    }
}
