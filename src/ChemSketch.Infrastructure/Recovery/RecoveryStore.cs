using System.Text.Json;
using ChemSketch.Domain.Documents;
using ChemSketch.Infrastructure.Persistence;

namespace ChemSketch.Infrastructure.Recovery;

public sealed class RecoveryStore
{
    private sealed record Envelope(string DocumentJson, string? OriginalPath, DateTimeOffset SavedAt);
    private readonly string directory;
    private readonly JsonDocumentSerializer serializer = new();
    private readonly LocalDocumentFileStore files = new();

    public RecoveryStore(string? directory = null)
    {
        this.directory = directory ?? Environment.GetEnvironmentVariable("CHEMSKETCH_DATA_DIR")
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ChemSketch", "Recovery");
    }

    public async Task WriteAsync(ChemicalDocument snapshot, string? originalPath)
    {
        Directory.CreateDirectory(directory);
        var envelope = new Envelope(serializer.Serialize(snapshot), originalPath, DateTimeOffset.UtcNow);
        await files.SaveAsync(Path.Combine(directory, snapshot.Id.ToString("N") + ".json"), JsonSerializer.Serialize(envelope));
    }

    public Task RemoveAsync(Guid documentId)
    {
        var path = Path.Combine(directory, documentId.ToString("N") + ".json");
        if (File.Exists(path))
            File.Delete(path);
        return Task.CompletedTask;
    }

    public async Task<RecoveryEntry?> LatestAsync()
    {
        if (!Directory.Exists(directory))
            return null;
        RecoveryEntry? latest = null;
        foreach (var path in Directory.EnumerateFiles(directory, "*.json"))
        {
            try
            {
                var envelope = JsonSerializer.Deserialize<Envelope>(await File.ReadAllTextAsync(path));
                if (envelope is null)
                    continue;
                var document = serializer.Deserialize(envelope.DocumentJson);
                if (Path.GetFileNameWithoutExtension(path) != document.Id.ToString("N"))
                    continue;
                if (latest is null || latest.SavedAt < envelope.SavedAt)
                    latest = new(document, envelope.OriginalPath, envelope.SavedAt);
            }
            catch (Exception error) when (error is IOException or JsonException or InvalidDataException or ArgumentException)
            {
                // Preserve unreadable drafts for manual recovery; they do not prevent startup.
            }
        }
        return latest;
    }
}
