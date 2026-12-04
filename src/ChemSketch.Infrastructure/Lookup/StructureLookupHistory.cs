using System.Text.Json;
using ChemSketch.Application.Documents;
using ChemSketch.Infrastructure.Persistence;

namespace ChemSketch.Infrastructure.Lookup;

public sealed record StructureLookupEntry(int Cid, string Name, string Formula, DateTimeOffset UsedAt);

/// <summary>Recent confirmed choices belong to app preferences, never the drawing or Undo history.</summary>
public sealed class StructureLookupHistory
{
    private readonly string path;
    private readonly SemaphoreSlim gate = new(1, 1);

    public StructureLookupHistory(string? directory = null)
    {
        var root = directory ?? Environment.GetEnvironmentVariable("CHEMSKETCH_DATA_DIR")
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ChemSketch");
        path = Path.Combine(root, "lookup-history.json");
    }

    public async Task<IReadOnlyList<StructureLookupEntry>> ReadAsync()
    {
        await gate.WaitAsync();
        try
        {
            return await ReadEntriesAsync();
        }
        finally { gate.Release(); }
    }

    public async Task RememberAsync(ResolvedStructure structure)
    {
        await gate.WaitAsync();
        try
        {
            var entries = await ReadEntriesAsync();
            var updated = new[] { new StructureLookupEntry(structure.Cid, structure.Name, structure.Formula, DateTimeOffset.UtcNow) }
                .Concat(entries.Where(entry => entry.Cid != structure.Cid)).Take(12).ToArray();
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await new LocalDocumentFileStore().SaveAsync(path, JsonSerializer.Serialize(updated));
        }
        finally { gate.Release(); }
    }

    public async Task ClearAsync()
    {
        await gate.WaitAsync();
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        finally { gate.Release(); }
    }

    private async Task<IReadOnlyList<StructureLookupEntry>> ReadEntriesAsync()
    {
        try
        {
            if (!File.Exists(path) || new FileInfo(path).Length > 64_000)
                return Array.Empty<StructureLookupEntry>();
            var entries = JsonSerializer.Deserialize<StructureLookupEntry[]>(await File.ReadAllTextAsync(path));
            return (entries ?? []).Where(entry => entry is not null && entry.Cid > 0
                    && entry.Name is { Length: > 0 and <= 500 } && entry.Formula is { Length: > 0 and <= 200 })
                .OrderByDescending(entry => entry.UsedAt).DistinctBy(entry => entry.Cid).Take(12).ToArray();
        }
        catch (Exception error) when (error is IOException or JsonException or UnauthorizedAccessException)
        {
            return Array.Empty<StructureLookupEntry>();
        }
    }
}
