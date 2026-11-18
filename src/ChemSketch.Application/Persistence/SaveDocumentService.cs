using ChemSketch.Application.Documents;

namespace ChemSketch.Application.Persistence;

public sealed class SaveDocumentService
{
    private readonly IDocumentSerializer serializer;
    private readonly IDocumentFileStore fileStore;

    public SaveDocumentService(IDocumentSerializer serializer, IDocumentFileStore fileStore)
    {
        ArgumentNullException.ThrowIfNull(serializer);
        ArgumentNullException.ThrowIfNull(fileStore);
        this.serializer = serializer;
        this.fileStore = fileStore;
    }

    public async Task SaveAsync(
        DocumentSession session,
        string filePath,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        cancellationToken.ThrowIfCancellationRequested();

        var snapshot = session.CaptureState();
        var contents = serializer.Serialize(snapshot.Document);
        await fileStore.SaveAsync(filePath, contents, cancellationToken);
        session.MarkSaved(snapshot);
    }
}
