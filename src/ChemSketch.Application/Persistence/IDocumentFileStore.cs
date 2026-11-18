namespace ChemSketch.Application.Persistence;

public interface IDocumentFileStore
{
    Task SaveAsync(string filePath, string contents, CancellationToken cancellationToken = default);
    Task<string> ReadAsync(string filePath, CancellationToken cancellationToken = default);
}
