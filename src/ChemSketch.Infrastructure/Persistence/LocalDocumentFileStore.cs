using System.Text;
using ChemSketch.Application.Persistence;

namespace ChemSketch.Infrastructure.Persistence;

public sealed class LocalDocumentFileStore : IDocumentFileStore
{
    public Task<string> ReadAsync(string filePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        return File.ReadAllTextAsync(filePath, Encoding.UTF8, cancellationToken);
    }

    public async Task SaveAsync(
        string filePath,
        string contents,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ArgumentNullException.ThrowIfNull(contents);
        var fullPath = Path.GetFullPath(filePath);
        var directory = Path.GetDirectoryName(fullPath)
            ?? throw new ArgumentException("Choose a local file path.", nameof(filePath));
        var temporaryPath = Path.Combine(directory, $".chemsketch-{Guid.NewGuid():N}.tmp");

        try
        {
            await File.WriteAllTextAsync(temporaryPath, contents, new UTF8Encoding(false), cancellationToken);
            File.Move(temporaryPath, fullPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }
}
