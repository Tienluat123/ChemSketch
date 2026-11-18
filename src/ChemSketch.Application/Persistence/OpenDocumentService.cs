using ChemSketch.Domain.Documents;

namespace ChemSketch.Application.Persistence;

public sealed class OpenDocumentService
{
    private readonly IDocumentSerializer serializer;
    private readonly IDocumentFileStore fileStore;

    public OpenDocumentService(IDocumentSerializer serializer, IDocumentFileStore fileStore)
    {
        ArgumentNullException.ThrowIfNull(serializer);
        ArgumentNullException.ThrowIfNull(fileStore);
        this.serializer = serializer;
        this.fileStore = fileStore;
    }

    public async Task<ChemicalDocument> OpenAsync(
        string filePath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        var contents = await fileStore.ReadAsync(filePath, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        return serializer.Deserialize(contents);
    }
}
