using System.Globalization;
using System.Text.Json;
using ChemSketch.Application.Lessons;

namespace ChemSketch.Infrastructure.Lessons;

// Một instance trong API giữ cổng ghi cho thư viện cục bộ; từng bài nằm trong một file nguyên tử.
public sealed class FileLessonRepository : ILessonRepository
{
    private readonly string directory;
    private readonly SemaphoreSlim gate = new(1, 1);
    private static readonly JsonSerializerOptions json = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public FileLessonRepository(string directory)
    {
        this.directory = Path.GetFullPath(directory);
        Directory.CreateDirectory(this.directory);
    }

    private string FilePath(Guid id) => Path.Combine(directory, id.ToString("N") + ".json");

    public async Task<LessonPage> SearchAsync(string query, int page, int pageSize, CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            var summaries = new List<LessonSummary>();
            foreach (var path in Directory.EnumerateFiles(directory, "*.json"))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var content = await ReadAsync(path, cancellationToken);
                if (content is null) continue;
                var searchable = content.Summary.Title + " " + content.Summary.Description + " " + content.Summary.Topic;
                if (CultureInfo.InvariantCulture.CompareInfo.IndexOf(searchable, query,
                    CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0)
                    summaries.Add(content.Summary);
            }
            var items = summaries.OrderByDescending(item => item.UpdatedAt).ThenBy(item => item.Id)
                .Skip((int)Math.Min((long)(page - 1) * pageSize, int.MaxValue)).Take(pageSize).ToArray();
            return new LessonPage(items, summaries.Count, page, pageSize);
        }
        finally { gate.Release(); }
    }

    public async Task<LessonContent?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken);
        try { return await ReadAsync(FilePath(id), cancellationToken); }
        finally { gate.Release(); }
    }

    public async Task<LessonContent> CreateAsync(LessonDraft draft, CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            var content = new LessonContent(new LessonSummary(Guid.NewGuid(), draft.Title, draft.Description,
                draft.Topic, DateTimeOffset.UtcNow, 1), draft.DocumentJson);
            await WriteAsync(content, cancellationToken);
            return content;
        }
        finally { gate.Release(); }
    }

    public async Task<LessonContent?> UpdateAsync(Guid id, LessonDraft draft, CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            var old = await ReadAsync(FilePath(id), cancellationToken);
            if (old is null) return null;
            if (old.Summary.Version != draft.ExpectedVersion) throw new LessonConflictException();
            var content = new LessonContent(new LessonSummary(id, draft.Title, draft.Description, draft.Topic,
                DateTimeOffset.UtcNow, checked(old.Summary.Version + 1)), draft.DocumentJson);
            await WriteAsync(content, cancellationToken);
            return content;
        }
        finally { gate.Release(); }
    }

    public async Task<bool> DeleteAsync(Guid id, long expectedVersion, CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            var old = await ReadAsync(FilePath(id), cancellationToken);
            if (old is null) return false;
            if (old.Summary.Version != expectedVersion) throw new LessonConflictException();
            cancellationToken.ThrowIfCancellationRequested();
            File.Delete(FilePath(id));
            return true;
        }
        finally { gate.Release(); }
    }

    private static async Task<LessonContent?> ReadAsync(string path, CancellationToken cancellationToken)
    {
        if (!File.Exists(path)) return null;
        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<LessonContent>(stream, json, cancellationToken)
            ?? throw new InvalidDataException("Không đọc được bài giảng trong thư viện.");
    }

    private async Task WriteAsync(LessonContent content, CancellationToken cancellationToken)
    {
        var target = FilePath(content.Summary.Id);
        var temporary = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await File.WriteAllTextAsync(temporary, JsonSerializer.Serialize(content, json), cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temporary, target, overwrite: true);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
}
